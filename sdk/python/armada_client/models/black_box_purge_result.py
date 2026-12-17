from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxPurgeResult")

_WIRE_NAMES = camel_names(
    "DryRun",
    "Matched",
    "Deleted",
    "Pending",
    "SkippedPinned",
    "BytesFreed",
    "SampleEntryIds",
)


@_attrs_define
class BlackBoxPurgeResult:
    """
    Attributes:
        dry_run (bool):
        matched (int):
        deleted (int):
        pending (int):
        skipped_pinned (int):
        bytes_freed (int):
        sample_entry_ids (list[str]):
    """

    dry_run: bool
    matched: int
    deleted: int
    pending: int
    skipped_pinned: int
    bytes_freed: int
    sample_entry_ids: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        dry_run = self.dry_run

        matched = self.matched

        deleted = self.deleted

        pending = self.pending

        skipped_pinned = self.skipped_pinned

        bytes_freed = self.bytes_freed

        sample_entry_ids = self.sample_entry_ids

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "DryRun": dry_run,
                "Matched": matched,
                "Deleted": deleted,
                "Pending": pending,
                "SkippedPinned": skipped_pinned,
                "BytesFreed": bytes_freed,
                "SampleEntryIds": sample_entry_ids,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        dry_run = d.pop("DryRun")

        matched = d.pop("Matched")

        deleted = d.pop("Deleted")

        pending = d.pop("Pending")

        skipped_pinned = d.pop("SkippedPinned")

        bytes_freed = d.pop("BytesFreed")

        sample_entry_ids = cast(list[str], d.pop("SampleEntryIds"))

        black_box_purge_result = cls(
            dry_run=dry_run,
            matched=matched,
            deleted=deleted,
            pending=pending,
            skipped_pinned=skipped_pinned,
            bytes_freed=bytes_freed,
            sample_entry_ids=sample_entry_ids,
        )

        black_box_purge_result.additional_properties = d
        return black_box_purge_result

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
