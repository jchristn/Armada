import { configureClient } from '../api/client.ts';

// Most tests count the requests of one call, so the contract check on first use is off here. contractCheck.test.ts
// turns it on.
configureClient({ checkContract: false });
