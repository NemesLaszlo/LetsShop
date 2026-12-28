import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ownDataExportRequest } from '../generated/@angular/common.gen';
import { Download, OwnDataApi } from '../own-data-api';
import { Server } from './server';

@Injectable()
export class ServerOwnDataApi extends OwnDataApi {
  private readonly server = inject(Server);

  download(): Observable<Download> {
    return this.server
      .file(ownDataExportRequest())
      .pipe(map((content) => ({ name: 'my-data.zip', content })));
  }
}
