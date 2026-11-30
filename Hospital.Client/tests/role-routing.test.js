import test from 'node:test';
import assert from 'node:assert/strict';
import { doctorRouteRedirect, roleLandingPath } from '../src/utils/roleRouting.js';

test('Doctor accounts land on the Doctor dashboard', () => {
  assert.equal(roleLandingPath('Doctor'), '/dashboard');
});

test('Patient accounts land on the Patient portal page', () => {
  assert.equal(roleLandingPath('Patient'), '/patient');
});

test('Admin accounts land on the protected Admin dashboard', () => {
  assert.equal(roleLandingPath('Admin'), '/admin/dashboard');
});

test('Patient accounts are redirected away from Doctor-only pages to their landing page', () => {
  assert.equal(doctorRouteRedirect('Patient'), '/patient');
});

test('Doctor accounts are allowed to enter Doctor-only pages', () => {
  assert.equal(doctorRouteRedirect('Doctor'), null);
});

test('Admin accounts are redirected away from Doctor-only pages to their Admin landing page', () => {
  assert.equal(doctorRouteRedirect('Admin'), '/admin/dashboard');
});

test('Role matching is case-insensitive', () => {
  assert.equal(roleLandingPath('pAtIeNt'), '/patient');
});

test('Unknown or missing roles are not granted a staff route', () => {
  assert.equal(roleLandingPath('Administrator'), '/access-denied');
  assert.equal(roleLandingPath(null), '/access-denied');
});
