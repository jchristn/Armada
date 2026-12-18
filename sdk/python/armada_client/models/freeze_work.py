from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.freezable_work_item import FreezableWorkItem


T = TypeVar("T", bound="FreezeWork")

_WIRE_NAMES = camel_names(
    "HeldCount",
    "RunningCount",
    "Held",
    "Running",
)


@_attrs_define
class FreezeWork:
    """
    Attributes:
        held_count (int):
        running_count (int):
        held (list[FreezableWorkItem]):
        running (list[FreezableWorkItem]):
    """

    held_count: int
    running_count: int
    held: list[FreezableWorkItem]
    running: list[FreezableWorkItem]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        held_count = self.held_count

        running_count = self.running_count

        held = []
        for held_item_data in self.held:
            held_item = held_item_data.to_dict()
            held.append(held_item)

        running = []
        for running_item_data in self.running:
            running_item = running_item_data.to_dict()
            running.append(running_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "HeldCount": held_count,
                "RunningCount": running_count,
                "Held": held,
                "Running": running,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.freezable_work_item import FreezableWorkItem  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        held_count = d.pop("HeldCount")

        running_count = d.pop("RunningCount")

        held = []
        _held = d.pop("Held")
        for held_item_data in _held:
            held_item = FreezableWorkItem.from_dict(held_item_data)

            held.append(held_item)

        running = []
        _running = d.pop("Running")
        for running_item_data in _running:
            running_item = FreezableWorkItem.from_dict(running_item_data)

            running.append(running_item)

        freeze_work = cls(
            held_count=held_count,
            running_count=running_count,
            held=held,
            running=running,
        )

        freeze_work.additional_properties = d
        return freeze_work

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
