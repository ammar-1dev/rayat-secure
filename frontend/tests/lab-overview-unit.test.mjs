import {test} from 'node:test';
import assert from 'node:assert/strict';
import {firstIncompleteModuleIndex, moduleCompletionStatus} from '../src/lessonLayout.ts';

test('overview module completion follows server section progress, not display order', () => {
  const module = {sections: [{id: 'intro'}, {id: 'practice'}]};
  assert.equal(moduleCompletionStatus(module, {'intro': 1}), false);
  assert.equal(moduleCompletionStatus(module, {'intro': 1, 'practice': 0}), true);
  assert.equal(moduleCompletionStatus(module, {}), false);
});

test('empty, malformed, or id-less modules are never shown as completed', () => {
  assert.equal(moduleCompletionStatus({sections: []}, {}), false);
  assert.equal(moduleCompletionStatus(null, {}), false);
  assert.equal(moduleCompletionStatus({sections: [{title: 'No id'}]}, {}), false);
});

test('the active module is the first incomplete item, and all-complete has no active item', () => {
  assert.equal(firstIncompleteModuleIndex([false, false, false]), 0);
  assert.equal(firstIncompleteModuleIndex([true, false, false]), 1);
  assert.equal(firstIncompleteModuleIndex([true, true]), -1);
  assert.equal(firstIncompleteModuleIndex([]), -1);
});
