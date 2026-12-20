import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { AuthApiService } from '../../../api-services/auth/auth-api.service';
import { RegisterCommand } from '../../../api-services/auth/auth-api.model';
import { BaseComponent } from '../../../core/components/base-classes/base-component';
import { applyServerErrors } from '../../../core/forms/server-errors';
import {
  AppValidators,
  CrossFieldErrorStateMatcher,
  PASSWORD_MIN_LENGTH
} from '../../../core/forms/validators';
import { USER_CONSTRAINTS } from '../../account/user-constraints';

/** Tipizirana forma registracije. Imena kontrola = imena polja API-ja (za applyServerErrors). */
interface RegisterForm {
  firstname: FormControl<string>;
  lastname: FormControl<string>;
  email: FormControl<string>;
  password: FormControl<string>;
  /** samo na frontendu – ne šalje se */
  confirmPassword: FormControl<string>;
  address: FormControl<string>;
  city: FormControl<string>;
}

/**
 * Coach registration (/auth/register).
 *
 * - pravilo lozinke kao na backendu (AppValidators.password) + hint ispod polja
 * - CROSS-FIELD validator "lozinke se ne podudaraju" (AppValidators.passwordsMatch na grupi),
 *   greška se prikazuje ispod polja potvrde (CrossFieldErrorStateMatcher)
 * - greške servera po polju (validator na backendu, 400) → applyServerErrors
 * - zauzet email provjerava handler na backendu (treba baza podataka): 409 i poruka
 *   "Email je već registrovan." u banneru iznad forme (applyServerErrors vraća ErrorDto.message)
 */
@Component({
  selector: 'app-register',
  standalone: false,
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss',
})
export class RegisterComponent extends BaseComponent {
  private readonly authApi = inject(AuthApiService);
  registrationSubmitted = false;

  private readonly limits = USER_CONSTRAINTS;
  protected readonly passwordMinLength = PASSWORD_MIN_LENGTH;
  /** polje "Ponovite lozinku" je u grešci i kad je greška 'passwordMismatch' na grupi */
  protected readonly passwordMatcher = new CrossFieldErrorStateMatcher('passwordMismatch');

  readonly form = new FormGroup<RegisterForm>(
    {
      firstname: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(this.limits.firstnameMaxLength)]
      }),
      lastname: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(this.limits.lastnameMaxLength)]
      }),
      email: new FormControl('', {
        nonNullable: true,
        validators: [
          Validators.required,
          Validators.email,
          Validators.maxLength(this.limits.emailMaxLength)
        ]
      }),
      password: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, AppValidators.password]
      }),
      confirmPassword: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required]
      }),
      address: new FormControl('', {
        nonNullable: true,
        validators: [Validators.maxLength(this.limits.addressMaxLength)]
      }),
      city: new FormControl('', {
        nonNullable: true,
        validators: [Validators.maxLength(this.limits.cityMaxLength)]
      })
    },
    // CROSS-FIELD: validator na GRUPI, jer poredi dva polja
    { validators: AppValidators.passwordsMatch('password', 'confirmPassword') }
  );

  onSubmit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.isLoading) {
      return;
    }

    const value = this.form.getRawValue();
    const payload: RegisterCommand = {
      firstname: value.firstname.trim(),
      lastname: value.lastname.trim(),
      email: value.email.trim(),
      password: value.password,
      // prazno polje → null (adresa i grad nisu obavezni)
      address: value.address.trim() || null,
      city: value.city.trim() || null
    };

    this.startLoading();
    this.authApi.register(payload).subscribe({
      next: () => {
        this.stopLoading();
        this.form.controls.password.reset();
        this.form.controls.confirmPassword.reset();
        this.registrationSubmitted = true;
      },
      // "email" → greška ispod polja Email; opšta poruka ide u banner iznad forme
      error: (err) => this.stopLoading(applyServerErrors(this.form, err))
    });
  }
}
