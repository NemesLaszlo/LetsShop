import { Observable } from 'rxjs';

export interface Download {
  name: string;
  content: Blob;
}

/** What the shop has stored about the signed-in customer. */
export abstract class OwnDataApi {
  /** One file with the profile, the addresses, the basket and the orders. */
  abstract download(): Observable<Download>;
}
