from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxDeleteResult")

_WIRE_NAMES = camel_names(
    "Requested",
    "Deleted",
    "Pending",
    "BytesFreed",
    "Skipped",
)


@_attrs_define
class BlackBoxDeleteResult:
    """
    Attributes:
        requested (int):
        deleted (int):
        pending (int):
        bytes_freed (int):
        skipped (list[str]):
    """

    requested: int
    deleted: int
    pending: int
    bytes_freed: int
    skipped: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        requested = self.requested

        deleted = self.deleted

        pending = self.pending

        bytes_freed = self.bytes_freed

        skipped = self.skipped

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Requested": requested,
                "Deleted": deleted,
                "Pending": pending,
                "BytesFreed": bytes_freed,
                "Skipped": skipped,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        requested = d.pop("Requested")

        deleted = d.pop("Deleted")

        pending = d.pop("Pending")

        bytes_freed = d.pop("BytesFreed")

        skipped = cast(list[str], d.pop("Skipped"))

        black_box_delete_result = cls(
            requested=requested,
            deleted=deleted,
            pending=pending,
            bytes_freed=bytes_freed,
            skipped=skipped,
        )

        black_box_delete_result.additional_properties = d
        return black_box_delete_result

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
