
## Strict Development Workflow

The developer is responsible for all Unity Editor testing.

Claude must follow these rules:

1. Never enter Play Mode or attempt to run gameplay tests.
2. Never independently modify scenes through the Unity Editor.
3. Never attempt to fix issues based on assumptions about runtime behavior.
4. Implement only the requested functionality.
5. After implementation, stop and report what changed.
6. Provide clear manual testing instructions for the developer.
7. Wait for the developer to report test results before making further changes.
8. Do not proceed to the next feature until the developer approves.
9. If a bug is reported, investigate its likely cause before modifying code.
10. Never make unrelated changes while fixing a reported issue.

### Required completion report

After every task, provide:
- Files created.
- Files modified.
- Components that need to be attached in Unity.
- Inspector settings that need configuration.
- Manual testing instructions.
- Known limitations or unresolved issues.

Do not claim something works unless it has been verified.
