import { Redirect, type Href } from 'expo-router';

/** /approvals: the old address of Needs You, showing only what waits for an answer. */
export default function ApprovalsRoute() {
  return <Redirect href={'/inbox?show=decisions' as Href} />;
}
