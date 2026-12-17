from ..enums import OpenStrEnum


class DeleteMultipleStatusEnum(OpenStrEnum):
    DELETED = "Deleted"
    NONE_DELETED = "NoneDeleted"
    PARTIALLY_DELETED = "PartiallyDeleted"
