import { useMemo, useState, type FormEvent } from 'react';
import { loadStripe } from '@stripe/stripe-js';
import { CardElement, Elements, useElements, useStripe } from '@stripe/react-stripe-js';
import { Alert } from './Alert';

interface StripeCardFormProps {
  publishableKey: string;
  clientSecret: string;
  onSaved: () => void;
  onCancel: () => void;
}

function cssVar(name: string, fallback: string): string {
  const value = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
  return value || fallback;
}

function CardForm({ clientSecret, onSaved, onCancel }: Omit<StripeCardFormProps, 'publishableKey'>) {
  const stripe = useStripe();
  const elements = useElements();
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const options = useMemo(() => ({
    hidePostalCode: false,
    style: {
      base: {
        color: cssVar('--text', '#1e293b'),
        fontFamily: '-apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif',
        fontSize: '16px',
        '::placeholder': { color: cssVar('--text-dim', '#5b6b80') },
      },
      invalid: { color: cssVar('--red', '#c81e1e') },
    },
  }), []);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (!stripe || !elements) return;
    const card = elements.getElement(CardElement);
    if (!card) return;
    setBusy(true);
    setError(null);
    const result = await stripe.confirmCardSetup(clientSecret, { payment_method: { card } });
    setBusy(false);
    if (result.error) {
      setError(result.error.message ?? 'The card could not be saved.');
      return;
    }
    onSaved();
  }

  return (
    <form onSubmit={onSubmit} className="form">
      <div className="form-group">
        <span className="label" id="card-label">Card</span>
        <div className="card-element" aria-labelledby="card-label">
          <CardElement options={options} />
        </div>
        <p className="field-hint">Card details go straight to our payment provider, Stripe. Armada never sees the card number.</p>
      </div>
      {error && <Alert tone="error">{error}</Alert>}
      <div className="form-actions">
        <button type="submit" className="btn btn-primary" disabled={!stripe || busy}>{busy ? 'Saving...' : 'Save card'}</button>
        <button type="button" className="btn" onClick={onCancel} disabled={busy}>Cancel</button>
      </div>
    </form>
  );
}

/** Card entry through Stripe's hosted card field and a SetupIntent. Loads Stripe.js from js.stripe.com/v3. */
export default function StripeCardForm({ publishableKey, clientSecret, onSaved, onCancel }: StripeCardFormProps) {
  const stripePromise = useMemo(() => loadStripe(publishableKey), [publishableKey]);
  return (
    <Elements stripe={stripePromise}>
      <CardForm clientSecret={clientSecret} onSaved={onSaved} onCancel={onCancel} />
    </Elements>
  );
}
