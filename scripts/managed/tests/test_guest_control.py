"""Software-only guest helper tests; no root install or real service/network operation."""
import importlib.machinery
import importlib.util
import json
from pathlib import Path
import stat
import subprocess
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import patch

source = Path(__file__).resolve().parents[1] / 'guest' / 'rayat-site-control'
loader = importlib.machinery.SourceFileLoader('rayat_site_control_under_test', str(source))
spec = importlib.util.spec_from_loader(loader.name, loader)
helper = importlib.util.module_from_spec(spec)
loader.exec_module(helper)

class GuestControlTests(unittest.TestCase):
    def test_fixed_allowlist_has_independent_services(self):
        self.assertEqual(helper.validate_sites({'version': 1, 'sites': {'shop': {'unit': 'rayat-shop.service'}, 'files': {'unit': 'rayat-files.service'}}}), {'shop': 'rayat-shop.service', 'files': 'rayat-files.service'})

    def test_malformed_site_ids_are_rejected(self):
        for value in ['', '../x', '/bin/sh', 'x;id', 'x y', 'x\ny', 'x$(id)', '--host=other', 'x' * 65, 'موقع']:
            with self.subTest(value=value), self.assertRaises(helper.ControlError):
                helper.validate_sites({'version': 1, 'sites': {value: {'unit': 'rayat-test.service'}}})

    def test_unit_cannot_be_an_argument_command_path_or_shell_expansion(self):
        for value in ['../evil.service', '/bin/sh', '--root.service', 'x;id.service', 'x.service\n', '$(id).service', 'x.socket', 'x*.service', 'x%h.service', 'a' * 128 + '.service']:
            with self.subTest(value=value), self.assertRaises(helper.ControlError):
                helper.validate_sites({'version': 1, 'sites': {'shop': {'unit': value}}})

    def test_unknown_fields_versions_and_duplicate_service_authority_are_rejected(self):
        for value in [None, [], {'version': True, 'sites': {}}, {'version': 2, 'sites': {}}, {'version': 1, 'sites': {}}, {'version': 1, 'sites': {'shop': {'unit': 'x.service', 'command': 'id'}}}, {'version': 1, 'sites': {'shop': {'unit': 'x.service'}, 'files': {'unit': 'x.service'}}}]:
            with self.subTest(value=value), self.assertRaises(helper.ControlError):
                helper.validate_sites(value)

    def test_duplicate_json_keys_cannot_redefine_an_allowlist(self):
        with self.assertRaises(helper.ControlError):
            json.loads('{"version":1,"sites":{"shop":{"unit":"a.service","unit":"b.service"}}}', object_pairs_hook=helper.unique_pairs)

    def test_only_approved_id_and_start_stop_can_reach_systemctl(self):
        def prohibited(*args, **kwargs):
            self.fail('An unapproved request executed a command')
        for action, site_id in [('restart', 'shop'), ('start', 'other'), ('start', '../shop'), ('stop', 'shop;id')]:
            with self.subTest(action=action, site=site_id), self.assertRaises(helper.ControlError):
                helper.control(action, site_id, {'shop': 'rayat-shop.service'}, prohibited)

    def test_start_and_stop_are_fixed_argument_arrays_with_no_inherited_environment(self):
        for action, probe in [('start', 0), ('stop', 3), ('stop', 4)]:
            calls = []
            def run(args, **kwargs):
                calls.append((args, kwargs))
                return SimpleNamespace(returncode=probe if 'is-active' in args else 0)
            with self.subTest(action=action, probe=probe):
                helper.control(action, 'shop', {'shop': 'rayat-shop.service'}, run)
                self.assertEqual(calls[0][0], ['/usr/bin/systemctl', '--no-ask-password', '--no-pager', action, 'rayat-shop.service'])
                self.assertNotIn('shell', calls[0][1])
                self.assertEqual(calls[0][1]['stdout'], subprocess.DEVNULL)
                self.assertNotIn('SYSTEMD_EDITOR', calls[0][1]['env'])
                self.assertEqual(calls[1][0][-3:], ['is-active', '--quiet', 'rayat-shop.service'])

    def test_failed_action_or_unconfirmed_state_is_not_reported_as_success(self):
        for action, first, second in [('start', 1, 0), ('start', 0, 3), ('stop', 0, 0), ('stop', 0, 1)]:
            calls = []
            def run(*args, **kwargs):
                calls.append(args)
                return SimpleNamespace(returncode=first if len(calls) == 1 else second)
            with self.subTest(action=action, first=first, second=second), self.assertRaises(helper.ControlError):
                helper.control(action, 'shop', {'shop': 'x.service'}, run)

    def test_trusted_path_rejects_links_and_non_root_or_writable_components(self):
        for mode, uid in [(stat.S_IFLNK | 0o777, 0), (stat.S_IFREG | 0o666, 0), (stat.S_IFREG | 0o644, 1000)]:
            with self.subTest(mode=mode, uid=uid), patch.object(helper.os, 'lstat', return_value=SimpleNamespace(st_mode=mode, st_uid=uid)), self.assertRaises(helper.ControlError):
                helper.trusted_path('/etc/rayat/sites.json')

    def test_cli_has_exactly_two_arguments_and_no_path_override(self):
        for args in [[], ['start'], ['start', 'shop', '--config', '/tmp/evil'], ['start', 'x;id'], ['restart', 'shop']]:
            with self.subTest(args=args), self.assertRaises(helper.ControlError):
                helper.main(args)

    def test_non_root_cannot_run_helper_and_errors_do_not_echo_input(self):
        with patch.object(helper.os, 'geteuid', return_value=1000), self.assertRaises(helper.ControlError):
            helper.main(['start', 'shop'])
        result = subprocess.run(['/usr/bin/python3', '-I', str(source), 'start', 'PRIVATE_VALUE;id'], capture_output=True, text=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(result.stderr.strip(), 'RayatSecure_GUEST_SERVICE_REJECTED')
        self.assertNotIn('PRIVATE_VALUE', result.stdout + result.stderr)

    def test_installer_is_syntax_valid_and_plan_does_not_install_or_call_systemctl(self):
        script = source.parent / 'install-site-control.sh'
        subprocess.run(['sh', '-n', str(script)], check=True)
        protected = [Path('/usr/local/sbin/rayat-site-control'), Path('/etc/rayat/sites.json'), Path('/etc/sudoers.d/rayat-site-control')]
        before = [p.exists() for p in protected]
        # This sandbox is not the guest. Only the non-mutating plan is executed.
        with tempfile.TemporaryDirectory() as temp:
            config = Path(temp) / 'sites.json'
            config.write_text('{"version":1,"sites":{"shop":{"unit":"rayat-shop.service"}}}')
            result = subprocess.run(['sh', str(script), 'nobody', str(config)], capture_output=True, text=True)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn('Plan only. No files were written.', result.stdout)
        self.assertEqual([p.exists() for p in protected], before)

if __name__ == '__main__':
    unittest.main(verbosity=2)
