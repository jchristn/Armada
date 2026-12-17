from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_storage_target_usage import BlackBoxStorageTargetUsage


T = TypeVar("T", bound="BackupRestoreBlackBox")

_WIRE_NAMES = camel_names(
    "DatabaseEntries",
    "ExternalEntries",
    "ExternalTargets",
    "ExternalEntryIds",
    "ExternalEntryIdsTruncated",
    "Message",
)


@_attrs_define
class BackupRestoreBlackBox:
    """
    Attributes:
        database_entries (int):
        external_entries (int):
        external_targets (list[BlackBoxStorageTargetUsage]):
        external_entry_ids (list[str]):
        external_entry_ids_truncated (bool):
        message (str):
    """

    database_entries: int
    external_entries: int
    external_targets: list[BlackBoxStorageTargetUsage]
    external_entry_ids: list[str]
    external_entry_ids_truncated: bool
    message: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        database_entries = self.database_entries

        external_entries = self.external_entries

        external_targets = []
        for external_targets_item_data in self.external_targets:
            external_targets_item = external_targets_item_data.to_dict()
            external_targets.append(external_targets_item)

        external_entry_ids = self.external_entry_ids

        external_entry_ids_truncated = self.external_entry_ids_truncated

        message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "DatabaseEntries": database_entries,
                "ExternalEntries": external_entries,
                "ExternalTargets": external_targets,
                "ExternalEntryIds": external_entry_ids,
                "ExternalEntryIdsTruncated": external_entry_ids_truncated,
                "Message": message,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_storage_target_usage import BlackBoxStorageTargetUsage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        database_entries = d.pop("DatabaseEntries")

        external_entries = d.pop("ExternalEntries")

        external_targets = []
        _external_targets = d.pop("ExternalTargets")
        for external_targets_item_data in _external_targets:
            external_targets_item = BlackBoxStorageTargetUsage.from_dict(external_targets_item_data)

            external_targets.append(external_targets_item)

        external_entry_ids = cast(list[str], d.pop("ExternalEntryIds"))

        external_entry_ids_truncated = d.pop("ExternalEntryIdsTruncated")

        message = d.pop("Message")

        backup_restore_black_box = cls(
            database_entries=database_entries,
            external_entries=external_entries,
            external_targets=external_targets,
            external_entry_ids=external_entry_ids,
            external_entry_ids_truncated=external_entry_ids_truncated,
            message=message,
        )

        backup_restore_black_box.additional_properties = d
        return backup_restore_black_box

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
