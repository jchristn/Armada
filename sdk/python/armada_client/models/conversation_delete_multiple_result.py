from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.delete_multiple_status_enum import DeleteMultipleStatusEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.delete_multiple_skipped import DeleteMultipleSkipped


T = TypeVar("T", bound="ConversationDeleteMultipleResult")

_WIRE_NAMES = camel_names(
    "Status",
    "Deleted",
    "DeletedIds",
    "Skipped",
)


@_attrs_define
class ConversationDeleteMultipleResult:
    """
    Attributes:
        status (DeleteMultipleStatusEnum):
        deleted (int):
        deleted_ids (list[str]):
        skipped (list[DeleteMultipleSkipped]):
    """

    status: DeleteMultipleStatusEnum
    deleted: int
    deleted_ids: list[str]
    skipped: list[DeleteMultipleSkipped]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status.value

        deleted = self.deleted

        deleted_ids = self.deleted_ids

        skipped = []
        for skipped_item_data in self.skipped:
            skipped_item = skipped_item_data.to_dict()
            skipped.append(skipped_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "Deleted": deleted,
                "DeletedIds": deleted_ids,
                "Skipped": skipped,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.delete_multiple_skipped import DeleteMultipleSkipped  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = DeleteMultipleStatusEnum(d.pop("Status"))

        deleted = d.pop("Deleted")

        deleted_ids = cast(list[str], d.pop("DeletedIds"))

        skipped = []
        _skipped = d.pop("Skipped")
        for skipped_item_data in _skipped:
            skipped_item = DeleteMultipleSkipped.from_dict(skipped_item_data)

            skipped.append(skipped_item)

        conversation_delete_multiple_result = cls(
            status=status,
            deleted=deleted,
            deleted_ids=deleted_ids,
            skipped=skipped,
        )

        conversation_delete_multiple_result.additional_properties = d
        return conversation_delete_multiple_result

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
