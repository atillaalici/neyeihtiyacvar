internal enum MigrationExecutionResult
{
    CommittedAndVerified = 0,
    RejectedBeforeExecution = 10,
    RolledBack = 11,
    RollbackUnconfirmed = 12,
    CommitOutcomeUnknown = 20,
    CommittedVerificationFailed = 21
}
