import { test, expect } from '@playwright/test';

const demoPassword = process.env.MEDICORE_E2E_PASSWORD;

async function signIn(page, email) {
  await page.goto('/login');
  await page.getByLabel('Email').fill(email);
  await page.getByRole('textbox', { name: 'Password' }).fill(demoPassword);
  await page.getByRole('button', { name: /sign in/i }).click();
}

test('patient can view clinical profile and book an available slot', async ({ page }) => {
  await signIn(page, 'patient01@medicore.example.test');
  await expect(page).toHaveURL(/\/patient(?:$|\/)/);
  await page.goto('/patient/clinical-profile');
  await expect(page.getByText('Blood type')).toBeVisible();
  await expect(page.getByText('Penicillin')).toBeVisible();
  await expect(page.getByText(/bpm/).first()).toBeVisible();

  await page.goto('/patient/book');
  await page.getByLabel('Doctor / specialty').selectOption('1');
  const dateInput = page.getByLabel('Date', { exact: true });
  const target = new Date(); target.setDate(target.getDate() + 8);
  while (target.getDay() === 0 || target.getDay() === 6) target.setDate(target.getDate() + 1);
  const date = `${target.getFullYear()}-${String(target.getMonth() + 1).padStart(2, '0')}-${String(target.getDate()).padStart(2, '0')}`;
  await dateInput.fill(date);
  const slotSelect = page.getByRole('combobox', { name: /Available appointment time/ });
  await expect(slotSelect).toBeEnabled();
  await slotSelect.selectOption({ index: 1 });
  await page.getByRole('button', { name: 'Request appointment' }).click();
  await expect(page).toHaveURL(/\/patient\/appointments/);
  await expect(page.getByText('Pending').first()).toBeVisible();
});

test('doctor can review assigned appointments and record a clinical visit', async ({ page }) => {
  await signIn(page, 'doctor01@medicore.example.test');
  await expect(page).toHaveURL(/\/dashboard/);
  await expect(page.getByRole('heading', { name: 'Assigned appointments' })).toBeVisible();
  await page.getByRole('button', { name: 'Add visit record' }).first().click();
  await page.getByLabel('Visit summary').fill('Synthetic E2E follow-up visit.');
  await page.getByLabel('Diagnosis').fill('Seasonal allergy follow-up');
  await page.getByLabel('Treatment plan').fill('Continue the synthetic care plan.');
  await page.getByLabel('Follow-up recommendation').fill('Review in four weeks.');
  await page.getByRole('button', { name: 'Save to patient chart' }).click();
  await expect(page.getByText('Clinical visit record saved to the assigned patient chart.')).toBeVisible();
});

test('admin can create a doctor from the protected dashboard', async ({ page }) => {
  await signIn(page, 'admin@medicore.example.test');
  await expect(page).toHaveURL(/\/admin\/dashboard/);
  await page.goto('/admin/doctors');
  await page.getByRole('button', { name: /add doctor/i }).click();
  const suffix = Date.now();
  await page.getByLabel('Full name').fill('Dr. Demo E2E Clinician');
  await page.getByLabel('Email', { exact: true }).fill(`doctor-e2e-${suffix}@example.test`);
  await page.getByLabel('Phone').fill('+1-202-555-0188');
  await page.getByLabel('Medical license number').fill(`DEMO-E2E-${suffix}`);
  const doctorForm = page.locator('.admin-doctor-form');
  await doctorForm.locator('select').nth(0).selectOption('1');
  await doctorForm.locator('select').nth(1).selectOption('1');
  await page.getByLabel('Qualifications').fill('MD, Board Certified');
  await page.getByRole('button', { name: 'Create and invite doctor' }).click();
  await expect(page.getByText('Doctor created and invitation sent.')).toBeVisible();
});

test('login password visibility preserves input and supports keyboard use', async ({ page }) => {
  await page.goto('/login');
  const password = page.getByRole('textbox', { name: 'Password' });
  await password.fill('SyntheticDemo123!');
  const toggle = page.getByRole('button', { name: 'Show password' });
  await toggle.focus(); await page.keyboard.press('Enter');
  await expect(password).toHaveAttribute('type', 'text');
  await expect(password).toHaveValue('SyntheticDemo123!');
});
