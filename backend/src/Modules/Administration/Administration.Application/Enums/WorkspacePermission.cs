namespace Administration.Application.Enums;

[Flags]
public enum WorkspacePermission
{
    None = 0,
    ListVariables = 1,
    WriteVariables = 2,
    ViewVariableValue = 4,
    CopyVariableValue = 8,
    AllVariables = ListVariables | WriteVariables | ViewVariableValue | CopyVariableValue
}
