from ..enums import OpenStrEnum


class EmployeeTemplateSourceEnum(OpenStrEnum):
    BUILT_IN = "BuiltIn"
    CUSTOM = "Custom"
    IMPORTED = "Imported"
    LIBRARY = "Library"
