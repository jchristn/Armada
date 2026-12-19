from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="RetrospectiveFindings")

_WIRE_NAMES = camel_names(
    "Recorded",
    "Total",
    "Fixed",
    "Rejected",
    "Deferred",
    "Duplicate",
    "Open",
    "Upheld",
)


@_attrs_define
class RetrospectiveFindings:
    """
    Attributes:
        recorded (bool):
        total (int):
        fixed (int):
        rejected (int):
        deferred (int):
        duplicate (int):
        open_ (int):
        upheld (int):
    """

    recorded: bool
    total: int
    fixed: int
    rejected: int
    deferred: int
    duplicate: int
    open_: int
    upheld: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        recorded = self.recorded

        total = self.total

        fixed = self.fixed

        rejected = self.rejected

        deferred = self.deferred

        duplicate = self.duplicate

        open_ = self.open_

        upheld = self.upheld

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Recorded": recorded,
                "Total": total,
                "Fixed": fixed,
                "Rejected": rejected,
                "Deferred": deferred,
                "Duplicate": duplicate,
                "Open": open_,
                "Upheld": upheld,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        recorded = d.pop("Recorded")

        total = d.pop("Total")

        fixed = d.pop("Fixed")

        rejected = d.pop("Rejected")

        deferred = d.pop("Deferred")

        duplicate = d.pop("Duplicate")

        open_ = d.pop("Open")

        upheld = d.pop("Upheld")

        retrospective_findings = cls(
            recorded=recorded,
            total=total,
            fixed=fixed,
            rejected=rejected,
            deferred=deferred,
            duplicate=duplicate,
            open_=open_,
            upheld=upheld,
        )

        retrospective_findings.additional_properties = d
        return retrospective_findings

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
