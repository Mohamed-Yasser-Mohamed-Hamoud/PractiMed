import { Component } from '@angular/core';
import { ForgotPasswordComponent } from '../../shared/components/forgot-password/forgot-password.component';

/** The student door of the forgotten-password page. */
@Component({
  selector: 'app-student-forgot-password',
  standalone: true,
  imports: [ForgotPasswordComponent],
  template: '<app-forgot-password role="student" />'
})
export class StudentForgotPasswordComponent {}
