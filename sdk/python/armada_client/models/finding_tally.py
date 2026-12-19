from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="FindingTally")

_WIRE_NAMES = camel_names(
    "Raised",
    "Upheld",
    "NotUpheld",
    "Unsettled",
)


@_attrs_define
class FindingTally:
    """
    Attributes:
        raised (int):
        upheld (int):
        not_upheld (int):
        unsettled (int):
    """

    raised: int
    upheld: int
    not_upheld: int
    unsettled: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        raised = self.raised

        upheld = self.upheld

        not_upheld = self.not_upheld

        unsettled = self.unsettled

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Raised": raised,
                "Upheld": upheld,
                "NotUpheld": not_upheld,
                "Unsettled": unsettled,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        raised = d.pop("Raised")

        upheld = d.pop("Upheld")

        not_upheld = d.pop("NotUpheld")

        unsettled = d.pop("Unsettled")

        finding_tally = cls(
            raised=raised,
            upheld=upheld,
            not_upheld=not_upheld,
            unsettled=unsettled,
        )

        finding_tally.additional_properties = d
        return finding_tally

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
