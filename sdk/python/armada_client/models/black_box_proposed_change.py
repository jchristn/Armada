from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_severity_enum import BlackBoxSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxProposedChange")

_WIRE_NAMES = camel_names(
    "Rank",
    "Title",
    "Change",
    "Severity",
    "CodePointers",
    "AcceptanceTest",
    "RuleId",
    "MissionBrief",
)


@_attrs_define
class BlackBoxProposedChange:
    """
    Attributes:
        rank (int):
        title (str):
        change (str):
        severity (BlackBoxSeverityEnum):
        code_pointers (list[str]):
        acceptance_test (None | str | Unset):
        rule_id (None | str | Unset):
        mission_brief (None | str | Unset):
    """

    rank: int
    title: str
    change: str
    severity: BlackBoxSeverityEnum
    code_pointers: list[str]
    acceptance_test: None | str | Unset = UNSET
    rule_id: None | str | Unset = UNSET
    mission_brief: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rank = self.rank

        title = self.title

        change = self.change

        severity = self.severity.value

        code_pointers = self.code_pointers

        acceptance_test: None | str | Unset
        if isinstance(self.acceptance_test, Unset):
            acceptance_test = UNSET
        else:
            acceptance_test = self.acceptance_test

        rule_id: None | str | Unset
        if isinstance(self.rule_id, Unset):
            rule_id = UNSET
        else:
            rule_id = self.rule_id

        mission_brief: None | str | Unset
        if isinstance(self.mission_brief, Unset):
            mission_brief = UNSET
        else:
            mission_brief = self.mission_brief

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Rank": rank,
                "Title": title,
                "Change": change,
                "Severity": severity,
                "CodePointers": code_pointers,
            }
        )
        if acceptance_test is not UNSET:
            field_dict["AcceptanceTest"] = acceptance_test
        if rule_id is not UNSET:
            field_dict["RuleId"] = rule_id
        if mission_brief is not UNSET:
            field_dict["MissionBrief"] = mission_brief

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rank = d.pop("Rank")

        title = d.pop("Title")

        change = d.pop("Change")

        severity = BlackBoxSeverityEnum(d.pop("Severity"))

        code_pointers = cast(list[str], d.pop("CodePointers"))

        def _parse_acceptance_test(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        acceptance_test = _parse_acceptance_test(d.pop("AcceptanceTest", UNSET))

        def _parse_rule_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rule_id = _parse_rule_id(d.pop("RuleId", UNSET))

        def _parse_mission_brief(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_brief = _parse_mission_brief(d.pop("MissionBrief", UNSET))

        black_box_proposed_change = cls(
            rank=rank,
            title=title,
            change=change,
            severity=severity,
            code_pointers=code_pointers,
            acceptance_test=acceptance_test,
            rule_id=rule_id,
            mission_brief=mission_brief,
        )

        black_box_proposed_change.additional_properties = d
        return black_box_proposed_change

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
