from ..enums import OpenStrEnum


class PlaybookDeliveryModeEnum(OpenStrEnum):
    ATTACH_INTO_WORKTREE = "AttachIntoWorktree"
    INLINE_FULL_CONTENT = "InlineFullContent"
    INSTRUCTION_WITH_REFERENCE = "InstructionWithReference"
