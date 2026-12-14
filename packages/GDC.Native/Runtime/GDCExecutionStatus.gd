@tool
class_name GDCExecutionStatus
extends RefCounted


enum Status {
	STOPPED,
	RUNNING,
	WAITING_FOR_INPUT,
	WAITING_FOR_CHOICE,
	WAITING_FOR_TIMER,
	PAUSED
}
