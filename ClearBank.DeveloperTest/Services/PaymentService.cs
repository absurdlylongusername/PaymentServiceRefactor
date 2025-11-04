using ClearBank.DeveloperTest.Data;
using ClearBank.DeveloperTest.Types;

namespace ClearBank.DeveloperTest.Services
{
    public class PaymentService(IAccountDataStore accountDataStore) : IPaymentService
    {
        /**
        *
        - Lookup the account the payment is being made from
        - Check the account is in a valid state to make the payment
        - Deduct the payment amount from the account's balance and update the account in the database
        */
        public MakePaymentResult MakePayment(MakePaymentRequest request)
        {
            if (request.Amount <= 0) return new(false);
            if (request.PaymentScheme == PaymentScheme.None) return new(false);
            if (string.IsNullOrWhiteSpace(request.DebtorAccountNumber)) return new(false);
            if (string.IsNullOrWhiteSpace(request.CreditorAccountNumber)) return new(false);

            var payingAccount = accountDataStore.GetAccount(request.DebtorAccountNumber);
            var receivingAccount = accountDataStore.GetAccount(request.CreditorAccountNumber);
            if (payingAccount is null || receivingAccount is null) return new(false);

            // Status checks
            if (receivingAccount.Status == AccountStatus.Disabled ||
                payingAccount.Status == AccountStatus.Disabled ||
                payingAccount.Status == AccountStatus.InboundPaymentsOnly)
            {
                return new(false);
            }

            // Ensure scheme is allowed by both accounts
            if (!payingAccount.AllowedPaymentSchemes.HasFlag(request.PaymentScheme) ||
                !receivingAccount.AllowedPaymentSchemes.HasFlag(request.PaymentScheme))
            {
                return new(false);
            }

            // Balance check
            if (payingAccount.Balance < request.Amount) return new(false);

            // Apply transfer
            payingAccount.Balance -= request.Amount;
            receivingAccount.Balance += request.Amount;

            accountDataStore.UpdateAccount(payingAccount);
            accountDataStore.UpdateAccount(receivingAccount);

            return new(true);
        }
    }
}
