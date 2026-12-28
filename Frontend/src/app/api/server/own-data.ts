import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { ApiService } from '@services/api/api.service';
import { ownDataExportRequest } from '@services/api/generated/@angular/common.gen';
import { Download, OwnDataApi } from '../own-data-api';

@Injectable()
export class ServerOwnDataApi extends OwnDataApi {
  private readonly server = inject(ApiService);

  download(): Observable<Download> {
    return this.server
      .file(ownDataExportRequest())
      .pipe(map((content) => ({ name: 'my-data.zip', content })));
  }
}
