import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { classifyIntent } from '@pymebot/core';
import { createSession, appendSegment, suggestAnswers } from '@pymebot/meeting';

describe('web smoke', () => {
  it('classifies spanish stock query', () => {
    assert.equal(classifyIntent('cuánto stock tengo'), 'product');
  });

  it('meeting copilot suggests answers from transcript', () => {
    let s = createSession({ title: 'Smoke', locale: 'es-MX' });
    s = appendSegment(s, {
      text: 'El presupuesto aprobado es de 15 mil pesos.',
      at: new Date().toISOString(),
    });
    const result = suggestAnswers(s, '¿Cuál es el presupuesto?');
    assert.ok(result.answers.length >= 2);
  });
});
