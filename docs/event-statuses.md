# Event Statuses

`EventStatus` describes an event's operational state. The normal lifecycle is:

`Registering` → `Closed` → `CalledToMarshall` → `Marshalling` → `Marshalled` → `Scheduled` → `InProgress` → `Completed` → `Scored`

`Cancelled` may be used instead of any normal lifecycle state when the event will not proceed.

`Completed` means the event itself has finished. `Scored` means its results and points have been finalised and published. Publishing all results for an event changes its status to `Scored`; unpublishing them changes it back to `Completed`. Both states count as completed event progress on the public and administrative dashboards. Event status badges render `Scored` with a gold trophy to distinguish it from `Completed`.
