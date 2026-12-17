from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_captain_priority import EmployeeCaptainPriority


T = TypeVar("T", bound="EmployeePriorityMatch")

_WIRE_NAMES = camel_names(
    "Index",
    "Priority",
    "Considered",
    "MatchCount",
    "EligibleCount",
    "FreeCount",
    "ReasonCode",
)


@_attrs_define
class EmployeePriorityMatch:
    """
    Attributes:
        index (int):
        priority (EmployeeCaptainPriority):
        considered (bool):
        match_count (int):
        eligible_count (int):
        free_count (int):
        reason_code (None | str | Unset):
    """

    index: int
    priority: EmployeeCaptainPriority
    considered: bool
    match_count: int
    eligible_count: int
    free_count: int
    reason_code: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        index = self.index

        priority = self.priority.to_dict()

        considered = self.considered

        match_count = self.match_count

        eligible_count = self.eligible_count

        free_count = self.free_count

        reason_code: None | str | Unset
        if isinstance(self.reason_code, Unset):
            reason_code = UNSET
        else:
            reason_code = self.reason_code

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Index": index,
                "Priority": priority,
                "Considered": considered,
                "MatchCount": match_count,
                "EligibleCount": eligible_count,
                "FreeCount": free_count,
            }
        )
        if reason_code is not UNSET:
            field_dict["ReasonCode"] = reason_code

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_captain_priority import EmployeeCaptainPriority  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        index = d.pop("Index")

        priority = EmployeeCaptainPriority.from_dict(d.pop("Priority"))

        considered = d.pop("Considered")

        match_count = d.pop("MatchCount")

        eligible_count = d.pop("EligibleCount")

        free_count = d.pop("FreeCount")

        def _parse_reason_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason_code = _parse_reason_code(d.pop("ReasonCode", UNSET))

        employee_priority_match = cls(
            index=index,
            priority=priority,
            considered=considered,
            match_count=match_count,
            eligible_count=eligible_count,
            free_count=free_count,
            reason_code=reason_code,
        )

        employee_priority_match.additional_properties = d
        return employee_priority_match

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
