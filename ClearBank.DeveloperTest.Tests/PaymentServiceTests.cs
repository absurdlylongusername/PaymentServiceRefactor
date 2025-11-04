using System.Collections.Generic;
using NUnit.Framework;
using ClearBank.DeveloperTest.Services;
using ClearBank.DeveloperTest.Types;
using ClearBank.DeveloperTest.Data;

namespace ClearBank.DeveloperTest.Tests;

[TestOf(nameof(PaymentService))]
public class PaymentServiceTests
{
    private sealed class TestAccountStore : IAccountDataStore
    {
        private readonly Dictionary<string, Account> _accounts = [];

        public void Seed(params Account[] accounts)
        {
            foreach (var a in accounts) _accounts[a.AccountNumber] = a;
        }

        public void Clear()
        {
            _accounts.Clear();
        }

        public Account? GetAccount(string accountNumber) =>
            _accounts.TryGetValue(accountNumber, out var a) ? a : null;

        public void UpdateAccount(Account account) =>
            _accounts[account.AccountNumber] = account;
    }

    private PaymentService Service { get; }
    private TestAccountStore Store { get; } = new();

    public PaymentServiceTests()
    {
        Service = new(Store);
    }


    [SetUp]
    public void Setup()
    {
        Store.Seed(new Account
        {
            AccountNumber = "A1",
            Balance = 100m,
            Status = AccountStatus.Live,
            AllowedPaymentSchemes = PaymentScheme.FasterPayments | PaymentScheme.Bacs
        },
        new Account
        {
            AccountNumber = "B1",
            Balance = 5m,
            Status = AccountStatus.Live,
            AllowedPaymentSchemes = PaymentScheme.FasterPayments
        });
    }

    [TearDown]
    public void TearDown()
    {
        Store.Clear();
    }

    [Test]
    public void MakePayment_Fails_IfAmountNotPositive()
    {
        // Arrange
        var request = new MakePaymentRequest
        {
            DebtorAccountNumber = "A1",
            CreditorAccountNumber = "B1",
            Amount = 0m,
            PaymentScheme = PaymentScheme.FasterPayments
        };

        // Act
        var result = Service.MakePayment(request);
        
        // Assert
        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void MakePayment_Fails_IfPaymentSchemeNone()
    {
        // Arrange
        var request = new MakePaymentRequest
        {
            DebtorAccountNumber = "A1",
            CreditorAccountNumber = "B1",
            Amount = 0m,
            PaymentScheme = PaymentScheme.None
        };

        // Act
        var result = Service.MakePayment(request);

        // Assert
        Assert.That(result.Success, Is.False);
    }

    [TestCase("A1", "B1", true)] // Both exist
    [TestCase("A1", "B2", false)] // Only one exists
    [TestCase("A2", "B1", false)]
    [TestCase("A2", "B2", false)] // Neither exist
    public void MakePayment_WorksAsIntended_IfAccountsDoNotExist(string debtorAccount, string creditorAccount, bool expectedResult)
    {
        // Arrange
        var request = new MakePaymentRequest
        {
            DebtorAccountNumber = debtorAccount,
            CreditorAccountNumber = creditorAccount,
            Amount = 1m,
            PaymentScheme = PaymentScheme.FasterPayments
        };

        // Act
        var result = Service.MakePayment(request);

        // Assert
        Assert.That(result.Success, Is.EqualTo(expectedResult));
    }

    [TestCase(AccountStatus.Live, AccountStatus.Disabled, false)] 
    [TestCase(AccountStatus.Disabled, AccountStatus.Live, false)] 
    [TestCase(AccountStatus.InboundPaymentsOnly, AccountStatus.Live, false)] 
    [TestCase(AccountStatus.Disabled, AccountStatus.Disabled, false)] 
    // Successes
    [TestCase(AccountStatus.Live, AccountStatus.Live, true)] 
    [TestCase(AccountStatus.Live, AccountStatus.InboundPaymentsOnly, true)] 
    public void MakePayment_WorksAsExpected_ForAccountStatus(AccountStatus debtorAccountStatus,
                                                             AccountStatus creditorAccountStatus,
                                                             bool expectedResult)
    {
        // Arrange
        var request = new MakePaymentRequest
        {
            DebtorAccountNumber = "A1",
            CreditorAccountNumber = "B1",
            Amount = 1m,
            PaymentScheme = PaymentScheme.FasterPayments
        };

        Store.Seed(new Account
        {
            AccountNumber = "A1",
            Balance = 100m,
            Status = debtorAccountStatus,
            AllowedPaymentSchemes = PaymentScheme.FasterPayments | PaymentScheme.Bacs
        },
        new Account
        {
            AccountNumber = "B1",
            Balance = 5m,
            Status = creditorAccountStatus,
            AllowedPaymentSchemes = PaymentScheme.FasterPayments
        });

        // Act
        var result = Service.MakePayment(request);

        // Assert
        Assert.That(result.Success, Is.EqualTo(expectedResult));
    }

    [TestCase(PaymentScheme.Bacs | PaymentScheme.FasterPayments, PaymentScheme.FasterPayments, PaymentScheme.FasterPayments, true)]
    [TestCase(PaymentScheme.FasterPayments | PaymentScheme.Chaps, PaymentScheme.Chaps, PaymentScheme.Chaps, true)]
    [TestCase(PaymentScheme.FasterPayments, PaymentScheme.FasterPayments | PaymentScheme.Bacs, PaymentScheme.Chaps, false)]
    [TestCase(PaymentScheme.FasterPayments, PaymentScheme.FasterPayments | PaymentScheme.Bacs | PaymentScheme.Chaps, PaymentScheme.FasterPayments, true)]
    [TestCase(PaymentScheme.FasterPayments, PaymentScheme.FasterPayments | PaymentScheme.Bacs | PaymentScheme.Chaps, PaymentScheme.Chaps, false)]
    [TestCase(PaymentScheme.FasterPayments, PaymentScheme.Bacs | PaymentScheme.Chaps, PaymentScheme.FasterPayments, false)]
    public void MakePayment_WorksAsExpected_ForPaymentScheme(PaymentScheme debtorPaymentScheme,
                                                             PaymentScheme creditorPaymentScheme,
                                                             PaymentScheme requestPaymentScheme,
                                                             bool expectedResult)
    {
        // Arrange
        var request = new MakePaymentRequest
        {
            DebtorAccountNumber = "A1",
            CreditorAccountNumber = "B1",
            Amount = 1m,
            PaymentScheme = requestPaymentScheme,
        };

        Store.Seed(new Account
        {
            AccountNumber = "A1",
            Balance = 100m,
            Status = AccountStatus.Live,
            AllowedPaymentSchemes = debtorPaymentScheme
        },
        new Account
        {
            AccountNumber = "B1",
            Balance = 5m,
            Status = AccountStatus.Live,
            AllowedPaymentSchemes = creditorPaymentScheme,
        });

        // Act
        var result = Service.MakePayment(request);

        // Assert
        Assert.That(result.Success, Is.EqualTo(expectedResult));
    }

    [Test]
    public void MakePayment_Fails_IfInsufficientBalance()
    {
        // Arrange
        var request = new MakePaymentRequest
        {
            DebtorAccountNumber = "A1",
            CreditorAccountNumber = "B1",
            Amount = 101m,
            PaymentScheme = PaymentScheme.FasterPayments
        };

        // Act
        var result = Service.MakePayment(request);

        // Assert
        Assert.That(result.Success, Is.False);
    }

    [TestCase(100, 50, 30)]
    [TestCase(30, 50, 20)]
    [TestCase(200, 0, 200)]
    public void MakePayment_Succeeds_AndTransfersBalance(decimal debtorBalance,
        decimal creditorBalance, decimal requestAmount)
    {
        // Arrange
        var request = new MakePaymentRequest
        {
            DebtorAccountNumber = "A1",
            CreditorAccountNumber = "B1",
            Amount = requestAmount,
            PaymentScheme = PaymentScheme.FasterPayments
        };

        Store.Seed(new Account
        {
            AccountNumber = "A1",
            Balance = debtorBalance,
            Status = AccountStatus.Live,
            AllowedPaymentSchemes = PaymentScheme.FasterPayments,
        },
        new Account
        {
            AccountNumber = "B1",
            Balance = creditorBalance,
            Status = AccountStatus.Live,
            AllowedPaymentSchemes = PaymentScheme.FasterPayments,
        });

        // Act

        var result = Service.MakePayment(request);

        // Assert
        Assert.That(result.Success, Is.True);
        Assert.That(Store.GetAccount("A1")?.Balance, Is.EqualTo(debtorBalance - requestAmount));
        Assert.That(Store.GetAccount("B1")?.Balance, Is.EqualTo(creditorBalance + requestAmount));
    }
}
