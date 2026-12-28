import { mergeApplicationConfig } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { environment } from '@environments/environment';
import { App } from './app/app';
import { appConfig } from './app/app.config';

async function start(): Promise<void> {
  const providers = await environment.loadProviders();
  await bootstrapApplication(App, mergeApplicationConfig(appConfig, { providers }));
}

void start();
