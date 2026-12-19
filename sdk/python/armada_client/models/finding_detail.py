from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.finding import Finding
    from ..models.finding_event import FindingEvent


T = TypeVar("T", bound="FindingDetail")

_WIRE_NAMES = camel_names(
    "Finding",
    "Events",
)


@_attrs_define
class FindingDetail:
    """
    Attributes:
        finding (Finding):
        events (list[FindingEvent]):
    """

    finding: Finding
    events: list[FindingEvent]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        finding = self.finding.to_dict()

        events = []
        for events_item_data in self.events:
            events_item = events_item_data.to_dict()
            events.append(events_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Finding": finding,
                "Events": events,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.finding import Finding  # noqa: PLC0415
        from ..models.finding_event import FindingEvent  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        finding = Finding.from_dict(d.pop("Finding"))

        events = []
        _events = d.pop("Events")
        for events_item_data in _events:
            events_item = FindingEvent.from_dict(events_item_data)

            events.append(events_item)

        finding_detail = cls(
            finding=finding,
            events=events,
        )

        finding_detail.additional_properties = d
        return finding_detail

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
