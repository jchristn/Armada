from ..enums import OpenStrEnum


class BatteryGraderTypeEnum(OpenStrEnum):
    BYTE_COMPARISON = "ByteComparison"
    COMMAND = "Command"
    MUTATION = "Mutation"
    RUBRIC = "Rubric"
    SEEDED_SET = "SeededSet"
