# Skills

A skill is a piece of markdown an employee reads in its prompt, under `## Skills`. A project profile names skills for every
mission in its vessels; since 2.0.0 an employee has skills of its own as well, and its Agent Card lists them.

## Who has a skill

| Way | How |
|---|---|
| Project profile | `ProjectProfile.Skills` names it, for every mission of the profile's vessels |
| Attached | `PUT /api/v1/employees/{id}/skills` with `{"Skills": ["skl_...", "Security review"]}` |
| Reach `Subtree` | The skill's `ReachEmployeeId` and everyone below it |
| Reach `Employee` | The skill's `ReachEmployeeId` alone |

`Reach` is `Tenant` by default: such a skill reaches nobody until a profile names it or it is attached. A mission's prompt
holds the profile's skills, then the employee's own, each once. Deleting a skill takes it off every employee.

## Who writes skills

A person writes skills as before: a regular user their own, a tenant admin tenant-wide ones. An employee writes skills for
the employees below it, with reach `Subtree` or `Employee` (`create_skill`, `update_skill`, `delete_skill`, under the
`Retune` authority). That is how an executive teaches its organization: one skill with reach `Subtree` on a director reaches
the whole team. A run never writes a tenant-wide skill, and a mission writes none. A person, or an employee above it,
attaches skills to an employee.

| Surface | Names |
|---|---|
| REST | `/api/v1/skills` as before; `GET` and `PUT /api/v1/employees/{id}/skills` |
| MCP | `create_skill`, `update_skill`, `delete_skill`; `enumerate` type `skills` |
| WebSocket | `create_skill`, `update_skill`, `delete_skill`, `get_employee_skills`, `set_employee_skills` |
| .NET | `client.Skills.GetForEmployeeAsync`, `SetForEmployeeAsync` |
