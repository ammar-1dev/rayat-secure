#!/usr/bin/env python3
"""INTENTIONALLY VULNERABLE disposable local-training target. Never publish this app directly.
No shell, host paths or platform keys are involved. The only mounted secrets are this student's flags.
"""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import urlparse, parse_qs
import html, json
class Target(BaseHTTPRequestHandler):
    server_version = 'RayatSecure-Disposable-Training/1'
    def log_message(self, *_): pass
    def do_GET(self):
        query = urlparse(self.path)
        code = 200; mime = 'text/html; charset=utf-8'
        if query.path == '/health':
            try:
                flags=json.loads(Path('/run/rayat/flags.json').read_text())
                assert flags and all(v.startswith('RayatSecure{') for v in flags.values())
                body=b'RayatSecure_READY'
            except Exception:
                code=503;body=b'NOT_READY'
            mime='text/plain'
        elif query.path == '/download':
            # Deliberate path traversal exercise INSIDE this isolated container only.
            name=parse_qs(query.query).get('path',['welcome.txt'])[0]
            try: body=(Path('/srv/notes')/name).read_bytes()[:65536];mime='application/octet-stream'
            except Exception: code=404;body=b'File not found';mime='text/plain'
        else:
            body=b'''<!doctype html><html lang="en"><meta charset="utf-8"><title>Disposable file service</title><body><h1>Training file service</h1><p>This is your disposable target, not the platform.</p><p>Only test the target assigned in your lab.</p><a href="/download?path=welcome.txt">Download a welcome note</a><p>Find the USER and ROOT flags using the intentionally unsafe file lookup. This is a demonstration, not an OS privilege-escalation certification.</p></body></html>'''
        self.send_response(code);self.send_header('Content-Type',mime);self.send_header('Content-Length',str(len(body)));self.end_headers();self.wfile.write(body)
ThreadingHTTPServer(('0.0.0.0',8080),Target).serve_forever()
