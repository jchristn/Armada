// Tracks one Claude Code runtime login on the throwaway Admiral (HOST_SERVER_URL, as the host reaches it), through
// the REST API as the default admin, so the Logins flow has a row to open. The login gets a directory of its own
// under the Admiral's managed login root and starts Unverified; nothing signs it in. Running the flow again finds
// the login it made before (the name is unique per host and harness).
var base = HOST_SERVER_URL;
var auth = http.post(base + '/api/v1/authenticate', {
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ email: 'admin@armada', password: 'password', tenantId: 'default' }),
});
if (!auth.ok) throw new Error('authenticate failed: ' + auth.status);
var headers = { 'X-Token': json(auth.body).Token, 'Content-Type': 'application/json' };
var loginName = 'personal@example.com';
var list = http.get(base + '/api/v1/runtime-logins?maxResults=100&runtime=ClaudeCode', { headers: headers });
if (!list.ok) throw new Error('list runtime logins failed: ' + list.status);
var existing = (json(list.body).Objects || []).filter(function (l) { return l.Name === loginName; })[0];
if (existing) {
  output.loginId = existing.Id;
} else {
  var created = http.post(base + '/api/v1/runtime-logins', {
    headers: headers,
    body: JSON.stringify({ Name: loginName, Runtime: 'ClaudeCode', Mode: 'ConfigDirectory', Notes: 'Seeded for the mobile E2E Logins flow' }),
  });
  if (!created.ok) throw new Error('create runtime login failed: ' + created.status + ' ' + created.body);
  output.loginId = json(created.body).Id;
}
