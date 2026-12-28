import { Component, inject, signal } from '@angular/core';
import { form, FormRoot } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { NewAccount } from '../../api/account-api';
import { links } from '../../core/links';
import { Session } from '../../core/session';
import { FormError } from '../../shared/form/form-error';
import { submission } from '../../shared/form/submission';
import { TextField } from '../../shared/form/text-field';
import { SubmitButton } from '../../shared/submit-button';
import { minimumPassword, newAccountRules } from './account-rules';

@Component({
  selector: 'app-register-page',
  imports: [FormError, FormRoot, RouterLink, SubmitButton, TextField],
  template: `
    <section class="panel stack">
      <h1>Create an account</h1>
      <form class="stack" [formRoot]="form">
        <app-form-error [form]="form" />
        <app-text-field label="User name" autocomplete="username" plain [field]="form.userName" />
        <app-text-field
          label="Email"
          type="email"
          autocomplete="email"
          plain
          [field]="form.email"
        />
        <app-text-field
          label="Password"
          type="password"
          autocomplete="new-password"
          [hint]="passwordHint"
          [field]="form.password"
        />
        <app-submit-button [busy]="form().submitting()">Create account</app-submit-button>
      </form>
    </section>
    <p class="below">Already have an account? <a [routerLink]="links.login">Sign in</a></p>
  `,
  styleUrl: '../../layout/account-page.scss',
})
export class RegisterPage {
  private readonly session = inject(Session);
  private readonly router = inject(Router);

  protected readonly links = links;
  protected readonly passwordHint = `At least ${minimumPassword} characters`;
  private readonly model = signal<NewAccount>({ userName: '', email: '', password: '' });
  protected readonly form = form(this.model, newAccountRules, {
    submission: submission(async (account: NewAccount) => {
      await this.session.register(account);
      await this.router.navigateByUrl(links.shop);
    }),
  });
}
