import { Component } from '@angular/core';
import { ForgotPasswordComponent } from '../../shared/components/forgot-password/forgot-password.component';

/** The facility door of the forgotten-password page. */
@Component({
  selector: 'app-provider-forgot-password',
  standalone: true,
  imports: [ForgotPasswordComponent],
  template: '<app-forgot-password role="provider" />'
})
export class ProviderForgotPasswordComponent {}
