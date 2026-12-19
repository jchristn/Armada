from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.lineage_outcome_enum import LineageOutcomeEnum
from ..models.lineage_root_kind_enum import LineageRootKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="LineageSummary")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "LineageId",
    "RootLineageId",
    "IsRoot",
    "RootKind",
    "Outcome",
    "Employees",
    "HighestHop",
    "GreatestDepth",
    "Turns",
    "Missions",
    "MissionsFailed",
    "ReworkRounds",
    "Findings",
    "GuardTrips",
    "HumanActs",
    "ActsBeyondRelease",
    "Landed",
    "Tokens",
    "CoordinationTokens",
    "CostMicros",
    "UnpricedTokens",
    "OpenedUtc",
    "ClosedUtc",
    "RolledUtc",
    "DurationMs",
    "ExecutiveId",
    "RootEmployeeId",
)


@_attrs_define
class LineageSummary:
    """
    Attributes:
        id (str):
        tenant_id (str):
        lineage_id (str):
        root_lineage_id (str):
        is_root (bool):
        root_kind (LineageRootKindEnum):
        outcome (LineageOutcomeEnum):
        employees (int):
        highest_hop (int):
        greatest_depth (int):
        turns (int):
        missions (int):
        missions_failed (int):
        rework_rounds (int):
        findings (int):
        guard_trips (int):
        human_acts (int):
        acts_beyond_release (int):
        landed (int):
        tokens (int):
        coordination_tokens (int):
        cost_micros (int):
        unpriced_tokens (int):
        opened_utc (datetime.datetime):
        closed_utc (datetime.datetime):
        rolled_utc (datetime.datetime):
        duration_ms (int):
        executive_id (None | str | Unset):
        root_employee_id (None | str | Unset):
    """

    id: str
    tenant_id: str
    lineage_id: str
    root_lineage_id: str
    is_root: bool
    root_kind: LineageRootKindEnum
    outcome: LineageOutcomeEnum
    employees: int
    highest_hop: int
    greatest_depth: int
    turns: int
    missions: int
    missions_failed: int
    rework_rounds: int
    findings: int
    guard_trips: int
    human_acts: int
    acts_beyond_release: int
    landed: int
    tokens: int
    coordination_tokens: int
    cost_micros: int
    unpriced_tokens: int
    opened_utc: datetime.datetime
    closed_utc: datetime.datetime
    rolled_utc: datetime.datetime
    duration_ms: int
    executive_id: None | str | Unset = UNSET
    root_employee_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        lineage_id = self.lineage_id

        root_lineage_id = self.root_lineage_id

        is_root = self.is_root

        root_kind = self.root_kind.value

        outcome = self.outcome.value

        employees = self.employees

        highest_hop = self.highest_hop

        greatest_depth = self.greatest_depth

        turns = self.turns

        missions = self.missions

        missions_failed = self.missions_failed

        rework_rounds = self.rework_rounds

        findings = self.findings

        guard_trips = self.guard_trips

        human_acts = self.human_acts

        acts_beyond_release = self.acts_beyond_release

        landed = self.landed

        tokens = self.tokens

        coordination_tokens = self.coordination_tokens

        cost_micros = self.cost_micros

        unpriced_tokens = self.unpriced_tokens

        opened_utc = utc_text(self.opened_utc)

        closed_utc = utc_text(self.closed_utc)

        rolled_utc = utc_text(self.rolled_utc)

        duration_ms = self.duration_ms

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        root_employee_id: None | str | Unset
        if isinstance(self.root_employee_id, Unset):
            root_employee_id = UNSET
        else:
            root_employee_id = self.root_employee_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "LineageId": lineage_id,
                "RootLineageId": root_lineage_id,
                "IsRoot": is_root,
                "RootKind": root_kind,
                "Outcome": outcome,
                "Employees": employees,
                "HighestHop": highest_hop,
                "GreatestDepth": greatest_depth,
                "Turns": turns,
                "Missions": missions,
                "MissionsFailed": missions_failed,
                "ReworkRounds": rework_rounds,
                "Findings": findings,
                "GuardTrips": guard_trips,
                "HumanActs": human_acts,
                "ActsBeyondRelease": acts_beyond_release,
                "Landed": landed,
                "Tokens": tokens,
                "CoordinationTokens": coordination_tokens,
                "CostMicros": cost_micros,
                "UnpricedTokens": unpriced_tokens,
                "OpenedUtc": opened_utc,
                "ClosedUtc": closed_utc,
                "RolledUtc": rolled_utc,
                "DurationMs": duration_ms,
            }
        )
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if root_employee_id is not UNSET:
            field_dict["RootEmployeeId"] = root_employee_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        lineage_id = d.pop("LineageId")

        root_lineage_id = d.pop("RootLineageId")

        is_root = d.pop("IsRoot")

        root_kind = LineageRootKindEnum(d.pop("RootKind"))

        outcome = LineageOutcomeEnum(d.pop("Outcome"))

        employees = d.pop("Employees")

        highest_hop = d.pop("HighestHop")

        greatest_depth = d.pop("GreatestDepth")

        turns = d.pop("Turns")

        missions = d.pop("Missions")

        missions_failed = d.pop("MissionsFailed")

        rework_rounds = d.pop("ReworkRounds")

        findings = d.pop("Findings")

        guard_trips = d.pop("GuardTrips")

        human_acts = d.pop("HumanActs")

        acts_beyond_release = d.pop("ActsBeyondRelease")

        landed = d.pop("Landed")

        tokens = d.pop("Tokens")

        coordination_tokens = d.pop("CoordinationTokens")

        cost_micros = d.pop("CostMicros")

        unpriced_tokens = d.pop("UnpricedTokens")

        opened_utc = datetime.datetime.fromisoformat(d.pop("OpenedUtc"))

        closed_utc = datetime.datetime.fromisoformat(d.pop("ClosedUtc"))

        rolled_utc = datetime.datetime.fromisoformat(d.pop("RolledUtc"))

        duration_ms = d.pop("DurationMs")

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_root_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_employee_id = _parse_root_employee_id(d.pop("RootEmployeeId", UNSET))

        lineage_summary = cls(
            id=id,
            tenant_id=tenant_id,
            lineage_id=lineage_id,
            root_lineage_id=root_lineage_id,
            is_root=is_root,
            root_kind=root_kind,
            outcome=outcome,
            employees=employees,
            highest_hop=highest_hop,
            greatest_depth=greatest_depth,
            turns=turns,
            missions=missions,
            missions_failed=missions_failed,
            rework_rounds=rework_rounds,
            findings=findings,
            guard_trips=guard_trips,
            human_acts=human_acts,
            acts_beyond_release=acts_beyond_release,
            landed=landed,
            tokens=tokens,
            coordination_tokens=coordination_tokens,
            cost_micros=cost_micros,
            unpriced_tokens=unpriced_tokens,
            opened_utc=opened_utc,
            closed_utc=closed_utc,
            rolled_utc=rolled_utc,
            duration_ms=duration_ms,
            executive_id=executive_id,
            root_employee_id=root_employee_id,
        )

        lineage_summary.additional_properties = d
        return lineage_summary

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
