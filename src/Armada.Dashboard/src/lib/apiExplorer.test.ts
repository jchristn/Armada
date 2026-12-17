import { buildCatalogOperations, buildExplorerOperations, schemaExample, type OpenApiSpec } from './apiExplorer';

const SPEC: OpenApiSpec = {
  paths: {
    '/api/v1/fleets/{id}': { get: { operationId: 'getFleetsById', summary: 'Get fleet', tags: ['Fleets'] } },
  },
  components: {
    schemas: {
      StateEnum: { type: 'string', enum: ['Idle', 'Working'] },
      Node: {
        type: 'object',
        properties: {
          Name: { type: 'string' },
          Note: { type: ['string', 'null'] },
          Count: { type: ['integer', 'null'] },
          State: { $ref: '#/components/schemas/StateEnum' },
          Previous: { anyOf: [{ $ref: '#/components/schemas/StateEnum' }, { type: 'null' }] },
          Parent: { $ref: '#/components/schemas/Node' },
          Children: { type: 'array', items: { $ref: '#/components/schemas/Node' } },
        },
      },
    },
  },
};

describe('schemaExample', () => {
  it('writes null where a property may be null and ends a schema that contains itself', () => {
    expect(schemaExample({ $ref: '#/components/schemas/Node' }, SPEC)).toEqual({
      Name: '', Note: null, Count: null, State: 'Idle', Previous: null, Parent: {}, Children: [],
    });
  });
});

describe('operation ids', () => {
  it('are the same from the document and from the built-in catalog', () => {
    const catalog = { contractVersion: '2.0.0', routes: [{ method: 'get', path: '/api/v1/fleets/{id}', summary: 'Get fleet', tag: 'Fleets', requestType: '', auth: 'Authenticated' }] };
    expect(buildExplorerOperations(SPEC).map((operation) => operation.id)).toEqual(buildCatalogOperations(catalog).map((operation) => operation.id));
  });
});
