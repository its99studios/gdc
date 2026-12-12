namespace GDC.Mono.Runtime;

public enum GDCExecutionStatus
{
	Stopped,
	Running,
	WaitingForInput,
	WaitingForChoice,
	WaitingForTimer,
	Paused
}
