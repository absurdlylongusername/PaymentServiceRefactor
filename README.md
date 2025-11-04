# ClearBank Technical Test Solution

This is my solution for the ClearBank technical test. The description of the test is in DESCRIPTION.md

## Explanation

### Data store 
Changed the account data store to be passed into the service as an interface instead of being created directly in the method from the configuration.

This reduces coupling via dependency injection and allows it to be tested, as well as not having the logic for determining what data store to use be inside of the service.

Assuming the config doesn't change over the lifetime of the application, the IAccountDataStore implementation can be set on program startup and registered in the .NET DI service.

### PaymentScheme

Account had AllowedPaymentSchemes as an `AllowedPaymentSchemes`, but the payment request PaymentScheme was of type `AllowedPaymentSchemes`.

Moreover, `AllowedPaymentSchemes` implies a plural number of payment schemes, and the code used `HasFlag` to check for the presence of a scheme in the account with a bit mask, but the way the code was written it was only possible for the Account to have one payment scheme with how the enum was set up.

To fix this, I deleted `AllowedPaymentSchemes` and just used `PaymentScheme` for both, and added the `[Flags]` attribute as well as ensuring all enum values were a power of 2.

This achieved the desired semantics of `AllowedPaymentSchemes` being a bit mask of the payment schemes of an account, and `HasFlag` now functions as intended.

### General refactoring

The structure of the code abysmal, with much repitition and it was not correct either.

I refactored the method entirely and reimplemented based purely on expectations of the contract and the data models in the codebase.

The switch case is removed, the redundant `result.Success = false/true` have been removed, and the conditions for failure have been simplified.

The method now fails fast for all failing conditions, returning a false success immediately.
I changed `MakePaymentResult` to a record, as it is semanticaly a readonly POCO representing a boolean and `Success` doesn't need to be mutable.

This allows for easy return using concise `new(true/false)` syntax.


I fixed the incorrectness of the method by ensuring it fails when:
-  payment amount is not positive
-  the payment scheme of the request is not supported by any accounts
-  The account status of either accounts isn't valid for the transaction
-  Either account does not exist
-  The debtor account has insufficient funds


The code also correctly transfers balance between both accounts.

I also enabled nullables on both main and test projects to be in line with expected standards for modern .NET codebases.

The original code seemed to permit payments with the debtor having negative balance if the scheme was Bacs: I used my own judgement to conclude that negative balance should be allowed in any scenario.

### What more I would do + extra comments

I would make the method thread safe somewhat. Updating bank balance transactions is a common example used in concurrency and multithreading lessons to illustrate what happens when you don't have a critical section.

I'd add proper guards to ensure that accounts could not be left in an invalid state if the method was accessed by multiple threads at a time.

`PaymentDate` doesn't seem to be used, and I couldn't think of a use for it, due to a lack of API for it: it's not referenced anywhere, and I can't change signature of MakePayment, and probably wouldn't want to. Payment information is supposed to be linked to the account, and the account should have a list of history of payments.

But I won't go too deep on details of that since there's not enough information on how it should be done, since this codebase is very isolated.

Would probably also refactor the tests a bit. Although it's necessarily that bad, there's a bit of repitition and it's current design isn't the way I normally write test fixtures, but it's what I came up with given the time constraints.
