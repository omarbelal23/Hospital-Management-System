import { useEffect, useRef } from 'react';

/**
 * Six separate digit boxes for a one-time code: numeric keypad on mobile,
 * auto-advance, backspace walks back, a pasted code fills every box, and each
 * box is labelled for screen readers.
 */
export default function OtpInput({ value, onChange, length = 6, disabled = false, invalid = false, autoFocus = false, label = 'Verification code' }) {
  const refs = useRef([]);
  const digits = Array.from({ length }, (_, index) => value[index] ?? '');

  useEffect(() => {
    if (autoFocus && !disabled) refs.current[0]?.focus();
  }, [autoFocus, disabled]);

  function commit(next) {
    onChange(next.slice(0, length));
  }

  function setDigit(index, digit) {
    const next = digits.slice();
    next[index] = digit;
    commit(next.join(''));
  }

  function handleChange(index, event) {
    const typed = event.target.value.replace(/\D/g, '');
    if (!typed) { setDigit(index, ''); return; }
    // A paste or an autofilled code arrives in one input.
    if (typed.length > 1) {
      const next = digits.slice();
      for (let offset = 0; offset < typed.length && index + offset < length; offset += 1) next[index + offset] = typed[offset];
      commit(next.join(''));
      const landing = Math.min(index + typed.length, length - 1);
      refs.current[landing]?.focus();
      return;
    }
    setDigit(index, typed);
    if (index < length - 1) refs.current[index + 1]?.focus();
  }

  function handleKeyDown(index, event) {
    if (event.key === 'Backspace') {
      if (digits[index]) { setDigit(index, ''); return; }
      event.preventDefault();
      if (index > 0) {
        setDigit(index - 1, '');
        refs.current[index - 1]?.focus();
      }
    }
    if (event.key === 'ArrowLeft' && index > 0) { event.preventDefault(); refs.current[index - 1]?.focus(); }
    if (event.key === 'ArrowRight' && index < length - 1) { event.preventDefault(); refs.current[index + 1]?.focus(); }
  }

  function handlePaste(event) {
    const pasted = (event.clipboardData?.getData('text') || '').replace(/\D/g, '');
    if (!pasted) return;
    event.preventDefault();
    commit(pasted);
    refs.current[Math.min(pasted.length, length) - 1]?.focus();
  }

  return <div className="otp-input" role="group" aria-label={label}>
    {digits.map((digit, index) => <input
      key={index}
      ref={(element) => { refs.current[index] = element; }}
      className="otp-digit"
      type="text"
      inputMode="numeric"
      pattern="[0-9]*"
      maxLength={index === 0 ? length : 1}
      autoComplete={index === 0 ? 'one-time-code' : 'off'}
      aria-label={`Digit ${index + 1} of ${length}`}
      aria-invalid={invalid || undefined}
      disabled={disabled}
      value={digit}
      onChange={(event) => handleChange(index, event)}
      onKeyDown={(event) => handleKeyDown(index, event)}
      onPaste={handlePaste}
      onFocus={(event) => event.target.select()}
    />)}
  </div>;
}
