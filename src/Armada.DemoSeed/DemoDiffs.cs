namespace Armada.DemoSeed
{
    /// <summary>
    /// The changes that the seeded reviews ask about, so that a person has something to read before answering.
    /// </summary>
    public static class DemoDiffs
    {
        /// <summary>
        /// The refund endpoint.
        /// </summary>
        public const string Refunds = """
            diff --git a/src/refunds/create.ts b/src/refunds/create.ts
            index 3b1f0c2..9d4e7aa 100644
            --- a/src/refunds/create.ts
            +++ b/src/refunds/create.ts
            @@ -1,8 +1,13 @@
             import { payments } from '../payments';
            +import { refundSchema } from './schema';
             
             export async function createRefund(request: Request): Promise<Response> {
            -  const { paymentId } = await request.json();
            +  const parsed = refundSchema.safeParse(await request.json());
            +  if (!parsed.success) return Response.json({ error: parsed.error.message }, { status: 400 });
            +  const { paymentId, amount } = parsed.data;
               const payment = await payments.read(paymentId);
               if (!payment) return Response.json({ error: 'Payment not found' }, { status: 404 });
            -  return Response.json(await payments.refund(payment, payment.amount));
            +  const left = payment.amount - payment.refunded;
            +  if (amount > left) return Response.json({ error: `At most ${left} can be refunded` }, { status: 409 });
            +  return Response.json(await payments.refund(payment, amount));
             }
            diff --git a/src/refunds/schema.ts b/src/refunds/schema.ts
            new file mode 100644
            index 0000000..5c2d9e1
            --- /dev/null
            +++ b/src/refunds/schema.ts
            @@ -0,0 +1,6 @@
            +import { z } from 'zod';
            +
            +export const refundSchema = z.object({
            +  paymentId: z.string().min(1),
            +  amount: z.number().int().positive(),
            +});

            """;

        /// <summary>
        /// The steps of the checkout.
        /// </summary>
        public const string CheckoutSteps = """
            diff --git a/src/checkout/Checkout.tsx b/src/checkout/Checkout.tsx
            index 71c0b1d..e52af90 100644
            --- a/src/checkout/Checkout.tsx
            +++ b/src/checkout/Checkout.tsx
            @@ -1,11 +1,17 @@
            +import { useState } from 'react';
             import { AddressForm } from './AddressForm';
             import { PaymentForm } from './PaymentForm';
             
            +const STEPS = ['Address', 'Payment'];
            +
             export function Checkout() {
            +  const [step, setStep] = useState(0);
               return (
                 <form>
            -      <AddressForm />
            -      <PaymentForm />
            +      <ol aria-label="Checkout steps">
            +        {STEPS.map((name, i) => <li key={name} aria-current={i === step ? 'step' : undefined}>{name}</li>)}
            +      </ol>
            +      {step === 0 ? <AddressForm onDone={() => setStep(1)} /> : <PaymentForm onBack={() => setStep(0)} />}
                 </form>
               );
             }

            """;
    }
}
