// A request that is not carried out, with the HTTP status and the words for the person.
export class Refused extends Error {
  constructor(status, message) {
    super(message);
    this.status = status;
  }
}
