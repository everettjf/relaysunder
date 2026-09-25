namespace SignalFront;

public enum CommandFailure { None, InvalidOwner, Rejected }

// Message retains existing domain feedback for compatibility; views own localization.
public readonly record struct CommandResult(bool Accepted, CommandFailure Failure, string Message)
{
    public static CommandResult Success => new(true,CommandFailure.None,"");
}
