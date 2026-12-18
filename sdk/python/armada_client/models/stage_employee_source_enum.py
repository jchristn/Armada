from ..enums import OpenStrEnum


class StageEmployeeSourceEnum(OpenStrEnum):
    ASSIGNMENT = "Assignment"
    BUILT_IN = "BuiltIn"
    NONE = "None"
    SHARED = "Shared"
    STAGE = "Stage"
    SUBTREE = "Subtree"
