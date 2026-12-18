from ..enums import OpenStrEnum


class AgentCardLintCodeEnum(OpenStrEnum):
    MISSING_DESCRIPTION = "MissingDescription"
    NO_SKILLS = "NoSkills"
    OVER_SIZE_LIMIT = "OverSizeLimit"
    SKILL_WITHOUT_EXAMPLE = "SkillWithoutExample"
