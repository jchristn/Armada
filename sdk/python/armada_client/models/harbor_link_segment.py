from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.harbor_link_segment_state_enum import HarborLinkSegmentStateEnum
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="HarborLinkSegment")

_WIRE_NAMES = camel_names(
    "State",
    "StartUtc",
    "EndUtc",
)


@_attrs_define
class HarborLinkSegment:
    """
    Attributes:
        state (HarborLinkSegmentStateEnum):
        start_utc (datetime.datetime):
        end_utc (datetime.datetime):
    """

    state: HarborLinkSegmentStateEnum
    start_utc: datetime.datetime
    end_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        state = self.state.value

        start_utc = utc_text(self.start_utc)

        end_utc = utc_text(self.end_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "State": state,
                "StartUtc": start_utc,
                "EndUtc": end_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        state = HarborLinkSegmentStateEnum(d.pop("State"))

        start_utc = datetime.datetime.fromisoformat(d.pop("StartUtc"))

        end_utc = datetime.datetime.fromisoformat(d.pop("EndUtc"))

        harbor_link_segment = cls(
            state=state,
            start_utc=start_utc,
            end_utc=end_utc,
        )

        harbor_link_segment.additional_properties = d
        return harbor_link_segment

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
