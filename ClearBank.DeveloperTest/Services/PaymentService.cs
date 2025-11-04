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

            var debtorAccount = accountDataStore.GetAccount(request.DebtorAccountNumber);
            var creditorAccount = accountDataStore.GetAccount(request.CreditorAccountNumber);
            if (debtorAccount is null || creditorAccount is null) return new(false);

            // Status checks
            if (creditorAccount.Status == AccountStatus.Disabled ||
                debtorAccount.Status == AccountStatus.Disabled ||
                debtorAccount.Status == AccountStatus.InboundPaymentsOnly)
            {
                return new(false);
            }

            // Ensure scheme is allowed by both accounts
            if (!debtorAccount.AllowedPaymentSchemes.HasFlag(request.PaymentScheme) ||
                !creditorAccount.AllowedPaymentSchemes.HasFlag(request.PaymentScheme))
            {
                return new(false);
            }

            // Balance check
            if (debtorAccount.Balance < request.Amount) return new(false);

            // Apply transfer
            debtorAccount.Balance -= request.Amount;
            creditorAccount.Balance += request.Amount;

            accountDataStore.UpdateAccount(debtorAccount);
            accountDataStore.UpdateAccount(creditorAccount);

            return new(true);
        }
    }
}
