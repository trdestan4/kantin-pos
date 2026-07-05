# Payment State Machine
Payment states are Created, SentToTerminal, WaitingForCard, Processing, Approved, Declined, Cancelled, Timeout, Unknown, and ReconciliationRequired. Timeout and Unknown are uncertain, not declines, and require explicit reconciliation rather than blind retry.
