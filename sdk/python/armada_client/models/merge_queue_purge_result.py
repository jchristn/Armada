from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.merge_queue_purge_skipped import MergeQueuePurgeSkipped


T = TypeVar("T", bound="MergeQueuePurgeResult")

_WIRE_NAMES = camel_names(
    "Status",
    "EntriesPurged",
    "Skipped",
)


@_attrs_define
class MergeQueuePurgeResult:
    """
    Attributes:
        status (str):
        entries_purged (int):
        skipped (list[MergeQueuePurgeSkipped]):
    """

    status: str
    entries_purged: int
    skipped: list[MergeQueuePurgeSkipped]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status

        entries_purged = self.entries_purged

        skipped = []
        for skipped_item_data in self.skipped:
            skipped_item = skipped_item_data.to_dict()
            skipped.append(skipped_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "EntriesPurged": entries_purged,
                "Skipped": skipped,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.merge_queue_purge_skipped import MergeQueuePurgeSkipped  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("Status")

        entries_purged = d.pop("EntriesPurged")

        skipped = []
        _skipped = d.pop("Skipped")
        for skipped_item_data in _skipped:
            skipped_item = MergeQueuePurgeSkipped.from_dict(skipped_item_data)

            skipped.append(skipped_item)

        merge_queue_purge_result = cls(
            status=status,
            entries_purged=entries_purged,
            skipped=skipped,
        )

        merge_queue_purge_result.additional_properties = d
        return merge_queue_purge_result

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
