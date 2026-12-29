from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.delete_multiple_skipped import DeleteMultipleSkipped


T = TypeVar("T", bound="ConversationFolderDeleteResult")

_WIRE_NAMES = camel_names(
    "Complete",
    "DeletedFolders",
    "DeletedConversations",
    "RemainingConversations",
    "Skipped",
)


@_attrs_define
class ConversationFolderDeleteResult:
    """
    Attributes:
        complete (bool):
        deleted_folders (int):
        deleted_conversations (int):
        remaining_conversations (int):
        skipped (list[DeleteMultipleSkipped]):
    """

    complete: bool
    deleted_folders: int
    deleted_conversations: int
    remaining_conversations: int
    skipped: list[DeleteMultipleSkipped]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        complete = self.complete

        deleted_folders = self.deleted_folders

        deleted_conversations = self.deleted_conversations

        remaining_conversations = self.remaining_conversations

        skipped = []
        for skipped_item_data in self.skipped:
            skipped_item = skipped_item_data.to_dict()
            skipped.append(skipped_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Complete": complete,
                "DeletedFolders": deleted_folders,
                "DeletedConversations": deleted_conversations,
                "RemainingConversations": remaining_conversations,
                "Skipped": skipped,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.delete_multiple_skipped import DeleteMultipleSkipped  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        complete = d.pop("Complete")

        deleted_folders = d.pop("DeletedFolders")

        deleted_conversations = d.pop("DeletedConversations")

        remaining_conversations = d.pop("RemainingConversations")

        skipped = []
        _skipped = d.pop("Skipped")
        for skipped_item_data in _skipped:
            skipped_item = DeleteMultipleSkipped.from_dict(skipped_item_data)

            skipped.append(skipped_item)

        conversation_folder_delete_result = cls(
            complete=complete,
            deleted_folders=deleted_folders,
            deleted_conversations=deleted_conversations,
            remaining_conversations=remaining_conversations,
            skipped=skipped,
        )

        conversation_folder_delete_result.additional_properties = d
        return conversation_folder_delete_result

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
