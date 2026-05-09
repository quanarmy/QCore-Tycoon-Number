#!/usr/bin/env node
/*
 * Generate Tests/Reference/parity_cases.json by exercising
 * break_eternity.js across a wide spread of inputs and operations.
 *
 * The C# parity tests load this file and assert the C# port produces
 * matching results, with `tolerance` (relative) for arithmetic and
 * exact match for sign / layer / form.
 *
 * Usage:
 *     npm install break_eternity.js
 *     node gen_parity_cases.js > ../../Tests/Reference/parity_cases.json
 */

const Decimal = require('break_eternity.js');

function rnd(min, max) { return Math.random() * (max - min) + min; }
function pickLayer0() { return new Decimal(rnd(-1e15, 1e15)); }
function pickLayer1() { return Decimal.fromComponents(Math.random() < 0.5 ? -1 : 1, 1, rnd(-300, 300)); }
function pickLayer2() { return Decimal.fromComponents(1, 2, rnd(0.5, 1e15)); }
function pickLayerHi() { return Decimal.fromComponents(1, 2 + Math.floor(rnd(0, 6)), rnd(1, 1e15)); }
function pickSpecial() {
    const opts = [
        () => new Decimal(0),
        () => new Decimal(1),
        () => new Decimal(-1),
        () => new Decimal(NaN),
        () => Decimal.dInf,
        () => Decimal.dNegInf,
    ];
    return opts[Math.floor(rnd(0, opts.length))]();
}

function pickOperand() {
    const r = rnd(0, 1);
    if (r < 0.4) return pickLayer0();
    if (r < 0.7) return pickLayer1();
    if (r < 0.85) return pickLayer2();
    if (r < 0.95) return pickLayerHi();
    return pickSpecial();
}

const cases = [];

// Random binary ops.
const binaryOps = ['add', 'sub', 'mul', 'div', 'pow'];
for (const op of binaryOps) {
    for (let i = 0; i < 1000; i++) {
        const a = pickOperand();
        const b = pickOperand();
        let result;
        try { result = a[op](b); } catch (e) { continue; }
        cases.push({
            op,
            a: a.toString(),
            b: b.toString(),
            expected: result.toString(),
        });
    }
}

// Unary ops.
const unaryOps = ['log10', 'log2', 'ln', 'exp', 'sqrt', 'abs', 'recip'];
for (const op of unaryOps) {
    for (let i = 0; i < 500; i++) {
        const a = pickOperand();
        let result;
        try { result = a[op](); } catch (e) { continue; }
        cases.push({
            op,
            a: a.toString(),
            expected: result.toString(),
        });
    }
}

// Hyperops — tighter range, integer heights.
for (let i = 0; i < 200; i++) {
    const a = new Decimal(rnd(2, 10));
    const h = Math.floor(rnd(1, 6));
    cases.push({
        op: 'tetrate',
        a: a.toString(),
        b: h.toString(),
        expected: a.tetrate(h).toString(),
    });
}

console.log(JSON.stringify(cases, null, 2));
