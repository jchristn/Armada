/*
 * The resource catalogs against the contract. Their records are plain key/value maps, so the compiler does not see a key
 * the server never sends or a body it does not read. This reads the two catalog files with the TypeScript compiler and
 * compares them with the types of the shared client: every key an action, a description or a route reads from a record,
 * every field of a create form with its choices and its JSON template, every field an edit form offers, and that no body
 * or argument is cast past the compiler. A client type is itself compared with the server's by the client's tests.
 */
import * as assert from 'assert';
import * as path from 'path';
import { createRequire } from 'module';
import { before, describe, it } from 'node:test';
import type * as TS from 'typescript';

// out/test/unit -> the extension root.
const ROOT = path.resolve(__dirname, '..', '..', '..');
const ts = createRequire(path.join(ROOT, 'package.json'))('typescript') as typeof TS;
const FILES = ['resourceCatalog.ts', 'resourceCatalogExtras.ts'].map((f) => path.join(ROOT, 'src', 'surfaces', 'resources', f));
/** As resourceSpec.ts: fields no edit form offers. */
const COMMON_READ_ONLY = /^(id|tenantId|userId|ownerUserId|createdUtc|lastUpdateUtc|updatedUtc|createdByUserId|.*Count|.*Utc)$/;
/** Parts of a kind that get one of its records. */
const READERS = ['describe', 'route', 'presentStatus'];

type Parts = Map<string, TS.Expression>;

/** One kind of record, with what both catalogs say about it. */
interface Kind {
  parts: Parts;
  actions: TS.Expression[];
  list: Shape;
  get: Shape;
}

/** What a record holds: the types it is made of, and keys the catalog adds. */
interface Shape {
  types: TS.Type[];
  added: Set<string>;
}

let checker: TS.TypeChecker;
const kinds = new Map<string, Kind>();
const sources: TS.SourceFile[] = [];

const where = (node: TS.Node): string => {
  const file = node.getSourceFile();
  return `${path.basename(file.fileName)}:${file.getLineAndCharacterOfPosition(node.getStart()).line + 1}`;
};

function walk(node: TS.Node, visit: (node: TS.Node) => void): void {
  visit(node);
  ts.forEachChild(node, (child) => walk(child, visit));
}

function partsOf(node: TS.ObjectLiteralExpression): Parts {
  const parts: Parts = new Map();
  for (const p of node.properties) if (ts.isPropertyAssignment(p)) parts.set(p.name.getText().replace(/['"]/g, ''), p.initializer);
  return parts;
}

const literal = (node: TS.Expression | undefined): string | undefined => (node && ts.isStringLiteralLike(node) ? node.text : undefined);
const calls = (node: TS.Node, name: string): TS.CallExpression[] => {
  const found: TS.CallExpression[] = [];
  walk(node, (n) => { if (ts.isCallExpression(n) && n.expression.getText() === name) found.push(n); });
  return found;
};

/** The record types in a type: without null and undefined, and the element type of a list or a page. */
function records(type: TS.Type, element: boolean): TS.Type[] {
  const plain = checker.getNonNullableType(type);
  if (!element) return plain.isUnion() ? plain.types : [plain];
  const item = checker.getIndexTypeOfType(plain, ts.IndexKind.Number);
  if (item) return records(item, false);
  const objects = plain.getProperty('objects');
  return objects ? records(checker.getTypeOfSymbol(objects), true) : [];
}

/** What list() or get() gives, from the typed results it wraps and the keys it adds. */
function shapeOf(part: TS.Expression | undefined): Shape {
  const shape: Shape = { types: [], added: new Set() };
  if (!part) return shape;
  for (const call of calls(part, 'rowsOf')) shape.types.push(...records(checker.getTypeAtLocation(call.arguments[0]), true));
  for (const call of calls(part, 'asRecord')) shape.types.push(...records(checker.getTypeAtLocation(call.arguments[0]), false));
  walk(part, (n) => {
    if (!ts.isObjectLiteralExpression(n) || ts.isCallExpression(n.parent)) return;
    for (const p of n.properties) {
      if (ts.isPropertyAssignment(p)) shape.added.add(p.name.getText());
      // A row spread from a typed record; a spread ResourceRecord has no properties and adds nothing.
      else if (ts.isSpreadAssignment(p)) shape.types.push(...records(checker.getTypeAtLocation(p.expression), false));
    }
  });
  return shape;
}

const has = (shape: Shape, key: string): boolean => shape.added.has(key) || shape.types.some((t) => !!t.getProperty(key) || !!t.getStringIndexType());
const known = (shape: Shape): boolean => shape.types.some((t) => t.getProperties().length > 0);

/** Reports each key read from `name` in a function that its records do not have. */
function checkReads(fn: TS.Node, name: string, shape: Shape, idKey: string, problems: string[]): void {
  if (!known(shape)) return;
  const miss = (node: TS.Node, key: string): void => { if (!has(shape, key)) problems.push(`${where(node)} reads "${key}", which the record does not have`); };
  walk(fn, (n) => {
    if (ts.isCallExpression(n) && n.arguments[0]?.getText() === name) {
      if (n.expression.getText() === 'id') miss(n, 'id');
      if (n.expression.getText() === 'str') miss(n, literal(n.arguments[1]) ?? idKey);
    }
    if (ts.isPropertyAccessExpression(n) && n.expression.getText() === name) miss(n, n.name.text);
  });
}

/** Reads inside a function of the records it fetched itself: `const x = asRecord(...)` and the rows of `rowsOf(...)`. */
function checkFetched(fn: TS.Node, problems: string[]): void {
  walk(fn, (n) => {
    if (!ts.isVariableDeclaration(n) || !ts.isIdentifier(n.name) || !n.initializer || !ts.isCallExpression(n.initializer)) return;
    const name = n.name.text;
    const wrapper = n.initializer.expression.getText();
    if (wrapper !== 'asRecord' && wrapper !== 'rowsOf') return;
    const shape: Shape = { types: records(checker.getTypeAtLocation(n.initializer.arguments[0]), wrapper === 'rowsOf'), added: new Set() };
    if (wrapper === 'asRecord') checkReads(fn, name, shape, 'id', problems);
    else walk(fn, (m) => {
      if (!ts.isCallExpression(m) || !ts.isPropertyAccessExpression(m.expression) || m.expression.expression.getText() !== name) return;
      const row = m.arguments[0];
      if (row && ts.isArrowFunction(row) && row.parameters[0]) checkReads(row.body, row.parameters[0].name.getText(), shape, 'id', problems);
    });
  });
}

/** The type of the body a form's values are sent as: the argument of the client call that holds the form's data. */
function bodyOf(part: TS.Expression): TS.Type | undefined {
  if (!ts.isArrowFunction(part)) return undefined;
  const data = part.parameters[part.parameters.length - 1]?.name.getText();
  let body: TS.Type | undefined;
  walk(part.body, (n) => {
    if (body || !ts.isCallExpression(n) || !/^(api|host)\./.test(n.expression.getText())) return;
    const index = n.arguments.findIndex((a) => (ts.isAsExpression(a) ? a.expression : a).getText() === data);
    const parameter = index < 0 ? undefined : checker.getResolvedSignature(n)?.getParameters()[index];
    if (parameter) body = checker.getNonNullableType(checker.getTypeOfSymbolAtLocation(parameter, n));
  });
  return body;
}

/** A field of a body, whatever the case of its first letter (the server reads names without regard to case). */
const field = (body: TS.Type, key: string): TS.Symbol | undefined => body.getProperties().find((p) => p.name.toLowerCase() === key.toLowerCase());

/** What is wrong with a JSON value for a type. */
function misfit(value: unknown, type: TS.Type, at: string): string[] {
  const plain = checker.getNonNullableType(type);
  if (value === null) return [];
  if (Array.isArray(value)) {
    const item = checker.getIndexTypeOfType(plain, ts.IndexKind.Number);
    return item ? value.flatMap((v, i) => misfit(v, item, `${at}[${i}]`)) : [`${at} must not be a list`];
  }
  if (typeof value === 'object') {
    const properties = plain.getProperties();
    if (plain.flags & (ts.TypeFlags.StringLike | ts.TypeFlags.NumberLike) || (plain.isUnion() && plain.types.every((t) => t.isStringLiteral()))) return [`${at} must not be an object`];
    return Object.entries(value as object).flatMap(([key, v]) => {
      const property = properties.find((p) => p.name.toLowerCase() === key.toLowerCase());
      return property ? misfit(v, checker.getTypeOfSymbol(property), `${at}.${key}`) : [`${at}.${key} is not read`];
    });
  }
  const choices = plain.isUnion() ? plain.types : [plain];
  if (typeof value === 'string' && choices.every((t) => t.isStringLiteral()) && !choices.some((t) => t.isStringLiteral() && t.value === value)) return [`${at} cannot be "${value}"`];
  return [];
}

before(() => {
  const config = ts.parseJsonConfigFileContent(ts.readConfigFile(path.join(ROOT, 'tsconfig.json'), ts.sys.readFile).config, ts.sys, ROOT);
  const program = ts.createProgram(FILES, config.options);
  checker = program.getTypeChecker();
  for (const file of FILES) sources.push(program.getSourceFile(file) as TS.SourceFile);
  const merge = (key: string, parts: Parts): void => {
    const kind: Kind = kinds.get(key) ?? { parts: new Map(), actions: [], list: shapeOf(undefined), get: shapeOf(undefined) };
    kinds.set(key, kind);
    for (const [name, part] of parts) if (name === 'actions') kind.actions.push(part); else if (!kind.parts.has(name)) kind.parts.set(name, part);
  };
  const extra: Array<[string, Parts]> = [];
  for (const source of sources) walk(source, (n) => {
    if (ts.isObjectLiteralExpression(n)) {
      const parts = partsOf(n);
      const key = literal(parts.get('key'));
      if (key && parts.has('plural')) merge(key, parts);
    }
    if (ts.isCallExpression(n) && n.expression.getText() === 'add' && n.arguments[1] && ts.isObjectLiteralExpression(n.arguments[1])) extra.push([literal(n.arguments[0]) ?? '', partsOf(n.arguments[1])]);
    // set('mission', (spec) => { spec.update = ...; spec.editable = [...]; })
    if (ts.isCallExpression(n) && n.expression.getText() === 'set') walk(n, (m) => {
      if (ts.isBinaryExpression(m) && ts.isPropertyAccessExpression(m.left)) extra.push([literal(n.arguments[0]) ?? '', new Map([[m.left.name.text, m.right]])]);
    });
  });
  for (const [key, parts] of extra) if (kinds.has(key)) merge(key, parts);
  for (const kind of kinds.values()) {
    kind.list = shapeOf(kind.parts.get('list'));
    kind.get = kind.parts.has('get') ? shapeOf(kind.parts.get('get')) : kind.list;
  }
});

describe('resource catalogs and the contract', () => {
  it('finds the kinds of both catalogs', () => {
    for (const key of ['vessel', 'fleetActionRun', 'vesselHealth', 'importBatch', 'storage', 'mission']) assert.ok(kinds.has(key), key);
    assert.ok([...kinds.values()].filter((k) => known(k.list)).length > 30, 'the types of the records resolve');
  });

  it('reads only keys the records have', () => {
    const problems: string[] = [];
    for (const kind of kinds.values()) {
      const idKey = literal(kind.parts.get('idKey')) ?? 'id';
      if (known(kind.get) && !has(kind.get, idKey)) problems.push(`${where(kind.parts.get('get') ?? kind.parts.get('list') as TS.Node)} gives a record without its "${idKey}"`);
      for (const name of READERS) {
        const part = kind.parts.get(name);
        if (!part || !ts.isArrowFunction(part) || !part.parameters[0]) continue;
        // A description belongs to a row; a route to the opened record.
        checkReads(part.body, part.parameters[0].name.getText(), name === 'route' ? kind.get : kind.list, idKey, problems);
      }
      for (const actions of kind.actions) walk(actions, (n) => {
        if (!ts.isPropertyAssignment(n) || !['run', 'when', 'confirm'].includes(n.name.getText()) || !ts.isArrowFunction(n.initializer)) return;
        const parameter = n.initializer.parameters[0]?.name.getText();
        if (parameter) checkReads(n.initializer.body, parameter, kind.get, idKey, problems);
        checkFetched(n.initializer.body, problems);
      });
    }
    assert.deepStrictEqual(problems, []);
  });

  it('casts no argument of a client call past the compiler, except the values of a form', () => {
    const problems: string[] = [];
    for (const source of sources) walk(source, (n) => {
      if (!ts.isAsExpression(n) || n.type.kind !== ts.SyntaxKind.NeverKeyword) return;
      let form = false;
      for (let up: TS.Node = n.parent; up; up = up.parent) {
        if (ts.isPropertyAssignment(up) && ['create', 'update'].includes(up.name.getText())) form = true;
        if (ts.isBinaryExpression(up) && up.left.getText() === 'spec.update') form = true;
      }
      if (!form) problems.push(`${where(n)} ${n.getText().slice(0, 80)}`);
    });
    assert.deepStrictEqual(problems, []);
  });

  it('offers only form fields, choices and templates the server reads', () => {
    const problems: string[] = [];
    for (const [key, kind] of kinds) {
      const fields = kind.parts.get('createFields');
      const create = kind.parts.get('create');
      const created = create && bodyOf(create);
      if (created?.getProperties().length && fields && ts.isArrayLiteralExpression(fields)) {
        const offered = new Set<string>();
        for (const element of fields.elements) {
          if (!ts.isObjectLiteralExpression(element)) continue;
          const parts = partsOf(element);
          const name = literal(parts.get('key')) ?? '';
          offered.add(name.toLowerCase());
          const target = field(created, name);
          if (!target) {
            problems.push(`${where(element)} ${key}: "${name}" is not read when a record is created`);
            continue;
          }
          const type = checker.getTypeOfSymbol(target);
          const value = literal(parts.get('value'));
          if (value && literal(parts.get('kind')) === 'json') problems.push(...misfit(JSON.parse(value), type, `${where(element)} ${key}.${name}`));
          const options = parts.get('options');
          const given = options && ts.isCallExpression(options) && ts.isPropertyAccessExpression(options.expression) ? options.expression.expression : options;
          const choices = given && ts.isArrayLiteralExpression(given) ? given.elements.map((e) => (ts.isObjectLiteralExpression(e) ? literal(partsOf(e).get('value')) : literal(e))) : [];
          for (const choice of [...choices, literal(parts.get('type')) === 'select' ? value : undefined]) if (choice) problems.push(...misfit(choice, type, `${where(element)} ${key}.${name}`));
        }
        for (const p of created.getProperties()) if (!(p.flags & ts.SymbolFlags.Optional) && !offered.has(p.name.toLowerCase())) problems.push(`${where(fields)} ${key}: the form does not ask for "${p.name}", which is required`);
      }
      const update = kind.parts.get('update');
      const updated = update && bodyOf(update);
      if (!updated?.getProperties().length) continue;
      const words = (name: string): string[] | undefined => {
        const list = kind.parts.get(name);
        return list && ts.isArrayLiteralExpression(list) ? list.elements.map((e) => literal(e) ?? '') : undefined;
      };
      const idKey = literal(kind.parts.get('idKey')) ?? 'id';
      const readOnly = new Set([...(words('readOnly') ?? []), idKey]);
      const editable = words('editable') ?? [...new Set(kind.get.types.flatMap((t) => t.getProperties().map((p) => p.name)))].filter((k) => !COMMON_READ_ONLY.test(k) && !readOnly.has(k));
      for (const name of editable) if (!field(updated, name)) problems.push(`${where(update as TS.Node)} ${key}: an edited "${name}" is not read`);
    }
    assert.deepStrictEqual(problems, []);
  });
});
