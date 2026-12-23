# Security notes

SocBot executes registered PowerShell scripts as the signed-in Windows user. Voice input does not establish identity. The current implementation matches normalized phrases to registered scripts and does not support dynamic script arguments or a confirmation workflow.

Review imported scripts and keywords before use. Consider the privileges of the signed-in account and the physical environment around the microphone. Production-changing automation needs a separate authorization and confirmation design.

Scripts and command settings are stored in the user's local application data folder. Logs may contain system details. Follow organizational access and retention requirements. Windows execution policy and application-control rules remain in effect.

## Reporting

If the repository enables GitHub private vulnerability reporting, use that channel. Otherwise, contact the repository maintainers privately through their published contact information. Avoid posting sensitive details in public issues.
