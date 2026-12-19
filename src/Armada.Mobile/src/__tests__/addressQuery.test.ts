import { getStateFromPath } from 'expo-router/build/react-navigation/core/getStateFromPath';

// The query of an address comes from outside the app (a link in a push or another app). expo-router decodes it with
// decode-uri-component, which shims/decode-uri-component.js hands over in its fixed release.
describe('the query of an address', () => {
  const params = (query: string) => getStateFromPath(`missions?${query}`, { screens: { missions: 'missions' } })?.routes[0]?.params;

  it('is decoded', () => {
    expect(params('search=a%20b%C3%A9&status=Failed')).toEqual({ search: 'a bé', status: 'Failed' });
  });

  it('keeps going on percent signs that are no encoding', () => {
    expect(params('search=100%&note=%E0%A4%A')).toMatchObject({ search: '100%' });
  });

  it('does not stall on a long run of broken encodings', () => {
    const broken = '%ff'.repeat(4000);
    expect(params(`search=${broken}`)).toEqual({ search: expect.any(String) });
  });
});
