from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.retrospective_findings import RetrospectiveFindings


T = TypeVar("T", bound="LineageRetrospective")

_WIRE_NAMES = camel_names(
    "Id",
    "LineageId",
    "RootLineageId",
    "Final",
    "Lineages",
    "Missions",
    "MissionsFailed",
    "Turns",
    "ReworkRounds",
    "Findings",
    "Disputes",
    "Escalations",
    "GuardTrips",
    "AttentionActs",
    "AttentionWaitedMs",
    "Tokens",
    "EmployeeIds",
    "OpenedUtc",
    "ClosedUtc",
    "ElapsedMs",
    "CreatedUtc",
    "TenantId",
    "RootEmployeeId",
)


@_attrs_define
class LineageRetrospective:
    """
    Attributes:
        id (str):
        lineage_id (str):
        root_lineage_id (str):
        final (bool):
        lineages (int):
        missions (int):
        missions_failed (int):
        turns (int):
        rework_rounds (int):
        findings (RetrospectiveFindings):
        disputes (int):
        escalations (int):
        guard_trips (int):
        attention_acts (int):
        attention_waited_ms (int):
        tokens (int):
        employee_ids (list[str]):
        opened_utc (datetime.datetime):
        closed_utc (datetime.datetime):
        elapsed_ms (int):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        root_employee_id (None | str | Unset):
    """

    id: str
    lineage_id: str
    root_lineage_id: str
    final: bool
    lineages: int
    missions: int
    missions_failed: int
    turns: int
    rework_rounds: int
    findings: RetrospectiveFindings
    disputes: int
    escalations: int
    guard_trips: int
    attention_acts: int
    attention_waited_ms: int
    tokens: int
    employee_ids: list[str]
    opened_utc: datetime.datetime
    closed_utc: datetime.datetime
    elapsed_ms: int
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    root_employee_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        lineage_id = self.lineage_id

        root_lineage_id = self.root_lineage_id

        final = self.final

        lineages = self.lineages

        missions = self.missions

        missions_failed = self.missions_failed

        turns = self.turns

        rework_rounds = self.rework_rounds

        findings = self.findings.to_dict()

        disputes = self.disputes

        escalations = self.escalations

        guard_trips = self.guard_trips

        attention_acts = self.attention_acts

        attention_waited_ms = self.attention_waited_ms

        tokens = self.tokens

        employee_ids = self.employee_ids

        opened_utc = utc_text(self.opened_utc)

        closed_utc = utc_text(self.closed_utc)

        elapsed_ms = self.elapsed_ms

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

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
                "LineageId": lineage_id,
                "RootLineageId": root_lineage_id,
                "Final": final,
                "Lineages": lineages,
                "Missions": missions,
                "MissionsFailed": missions_failed,
                "Turns": turns,
                "ReworkRounds": rework_rounds,
                "Findings": findings,
                "Disputes": disputes,
                "Escalations": escalations,
                "GuardTrips": guard_trips,
                "AttentionActs": attention_acts,
                "AttentionWaitedMs": attention_waited_ms,
                "Tokens": tokens,
                "EmployeeIds": employee_ids,
                "OpenedUtc": opened_utc,
                "ClosedUtc": closed_utc,
                "ElapsedMs": elapsed_ms,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if root_employee_id is not UNSET:
            field_dict["RootEmployeeId"] = root_employee_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.retrospective_findings import RetrospectiveFindings  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        lineage_id = d.pop("LineageId")

        root_lineage_id = d.pop("RootLineageId")

        final = d.pop("Final")

        lineages = d.pop("Lineages")

        missions = d.pop("Missions")

        missions_failed = d.pop("MissionsFailed")

        turns = d.pop("Turns")

        rework_rounds = d.pop("ReworkRounds")

        findings = RetrospectiveFindings.from_dict(d.pop("Findings"))

        disputes = d.pop("Disputes")

        escalations = d.pop("Escalations")

        guard_trips = d.pop("GuardTrips")

        attention_acts = d.pop("AttentionActs")

        attention_waited_ms = d.pop("AttentionWaitedMs")

        tokens = d.pop("Tokens")

        employee_ids = cast(list[str], d.pop("EmployeeIds"))

        opened_utc = datetime.datetime.fromisoformat(d.pop("OpenedUtc"))

        closed_utc = datetime.datetime.fromisoformat(d.pop("ClosedUtc"))

        elapsed_ms = d.pop("ElapsedMs")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_root_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_employee_id = _parse_root_employee_id(d.pop("RootEmployeeId", UNSET))

        lineage_retrospective = cls(
            id=id,
            lineage_id=lineage_id,
            root_lineage_id=root_lineage_id,
            final=final,
            lineages=lineages,
            missions=missions,
            missions_failed=missions_failed,
            turns=turns,
            rework_rounds=rework_rounds,
            findings=findings,
            disputes=disputes,
            escalations=escalations,
            guard_trips=guard_trips,
            attention_acts=attention_acts,
            attention_waited_ms=attention_waited_ms,
            tokens=tokens,
            employee_ids=employee_ids,
            opened_utc=opened_utc,
            closed_utc=closed_utc,
            elapsed_ms=elapsed_ms,
            created_utc=created_utc,
            tenant_id=tenant_id,
            root_employee_id=root_employee_id,
        )

        lineage_retrospective.additional_properties = d
        return lineage_retrospective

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
