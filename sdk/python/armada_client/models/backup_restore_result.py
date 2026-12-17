from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.backup_restore_black_box import BackupRestoreBlackBox


T = TypeVar("T", bound="BackupRestoreResult")

_WIRE_NAMES = camel_names(
    "Status",
    "BackupPath",
    "SchemaVersion",
    "Message",
    "BlackBox",
)


@_attrs_define
class BackupRestoreResult:
    """
    Attributes:
        status (str):
        backup_path (str):
        schema_version (int):
        message (str):
        black_box (BackupRestoreBlackBox):
    """

    status: str
    backup_path: str
    schema_version: int
    message: str
    black_box: BackupRestoreBlackBox
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status

        backup_path = self.backup_path

        schema_version = self.schema_version

        message = self.message

        black_box = self.black_box.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "BackupPath": backup_path,
                "SchemaVersion": schema_version,
                "Message": message,
                "BlackBox": black_box,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.backup_restore_black_box import BackupRestoreBlackBox  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("Status")

        backup_path = d.pop("BackupPath")

        schema_version = d.pop("SchemaVersion")

        message = d.pop("Message")

        black_box = BackupRestoreBlackBox.from_dict(d.pop("BlackBox"))

        backup_restore_result = cls(
            status=status,
            backup_path=backup_path,
            schema_version=schema_version,
            message=message,
            black_box=black_box,
        )

        backup_restore_result.additional_properties = d
        return backup_restore_result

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
