from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.report_health_enum import ReportHealthEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.desk_entry import DeskEntry
    from ..models.desk_member import DeskMember


T = TypeVar("T", bound="Desk")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "TenantId",
    "Name",
    "Health",
    "HealthReasons",
    "Objectives",
    "Team",
    "Work",
    "Proposals",
    "Escalations",
    "Freezes",
    "Wakes",
    "Reports",
    "Truncated",
    "BuiltUtc",
    "Title",
    "LastBrief",
)


@_attrs_define
class Desk:
    """
    Attributes:
        employee_id (str):
        tenant_id (str):
        name (str):
        health (ReportHealthEnum):
        health_reasons (list[str]):
        objectives (list[DeskEntry]):
        team (list[DeskMember]):
        work (list[DeskEntry]):
        proposals (list[DeskEntry]):
        escalations (list[DeskEntry]):
        freezes (list[DeskEntry]):
        wakes (list[DeskEntry]):
        reports (list[DeskEntry]):
        truncated (list[str]):
        built_utc (datetime.datetime):
        title (None | str | Unset):
        last_brief (DeskEntry | None | Unset):
    """

    employee_id: str
    tenant_id: str
    name: str
    health: ReportHealthEnum
    health_reasons: list[str]
    objectives: list[DeskEntry]
    team: list[DeskMember]
    work: list[DeskEntry]
    proposals: list[DeskEntry]
    escalations: list[DeskEntry]
    freezes: list[DeskEntry]
    wakes: list[DeskEntry]
    reports: list[DeskEntry]
    truncated: list[str]
    built_utc: datetime.datetime
    title: None | str | Unset = UNSET
    last_brief: DeskEntry | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.desk_entry import DeskEntry  # noqa: PLC0415

        employee_id = self.employee_id

        tenant_id = self.tenant_id

        name = self.name

        health = self.health.value

        health_reasons = self.health_reasons

        objectives = []
        for objectives_item_data in self.objectives:
            objectives_item = objectives_item_data.to_dict()
            objectives.append(objectives_item)

        team = []
        for team_item_data in self.team:
            team_item = team_item_data.to_dict()
            team.append(team_item)

        work = []
        for work_item_data in self.work:
            work_item = work_item_data.to_dict()
            work.append(work_item)

        proposals = []
        for proposals_item_data in self.proposals:
            proposals_item = proposals_item_data.to_dict()
            proposals.append(proposals_item)

        escalations = []
        for escalations_item_data in self.escalations:
            escalations_item = escalations_item_data.to_dict()
            escalations.append(escalations_item)

        freezes = []
        for freezes_item_data in self.freezes:
            freezes_item = freezes_item_data.to_dict()
            freezes.append(freezes_item)

        wakes = []
        for wakes_item_data in self.wakes:
            wakes_item = wakes_item_data.to_dict()
            wakes.append(wakes_item)

        reports = []
        for reports_item_data in self.reports:
            reports_item = reports_item_data.to_dict()
            reports.append(reports_item)

        truncated = self.truncated

        built_utc = utc_text(self.built_utc)

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        last_brief: dict[str, Any] | None | Unset
        if isinstance(self.last_brief, Unset):
            last_brief = UNSET
        elif isinstance(self.last_brief, DeskEntry):
            last_brief = self.last_brief.to_dict()
        else:
            last_brief = self.last_brief

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "TenantId": tenant_id,
                "Name": name,
                "Health": health,
                "HealthReasons": health_reasons,
                "Objectives": objectives,
                "Team": team,
                "Work": work,
                "Proposals": proposals,
                "Escalations": escalations,
                "Freezes": freezes,
                "Wakes": wakes,
                "Reports": reports,
                "Truncated": truncated,
                "BuiltUtc": built_utc,
            }
        )
        if title is not UNSET:
            field_dict["Title"] = title
        if last_brief is not UNSET:
            field_dict["LastBrief"] = last_brief

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.desk_entry import DeskEntry  # noqa: PLC0415
        from ..models.desk_member import DeskMember  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        tenant_id = d.pop("TenantId")

        name = d.pop("Name")

        health = ReportHealthEnum(d.pop("Health"))

        health_reasons = cast(list[str], d.pop("HealthReasons"))

        objectives = []
        _objectives = d.pop("Objectives")
        for objectives_item_data in _objectives:
            objectives_item = DeskEntry.from_dict(objectives_item_data)

            objectives.append(objectives_item)

        team = []
        _team = d.pop("Team")
        for team_item_data in _team:
            team_item = DeskMember.from_dict(team_item_data)

            team.append(team_item)

        work = []
        _work = d.pop("Work")
        for work_item_data in _work:
            work_item = DeskEntry.from_dict(work_item_data)

            work.append(work_item)

        proposals = []
        _proposals = d.pop("Proposals")
        for proposals_item_data in _proposals:
            proposals_item = DeskEntry.from_dict(proposals_item_data)

            proposals.append(proposals_item)

        escalations = []
        _escalations = d.pop("Escalations")
        for escalations_item_data in _escalations:
            escalations_item = DeskEntry.from_dict(escalations_item_data)

            escalations.append(escalations_item)

        freezes = []
        _freezes = d.pop("Freezes")
        for freezes_item_data in _freezes:
            freezes_item = DeskEntry.from_dict(freezes_item_data)

            freezes.append(freezes_item)

        wakes = []
        _wakes = d.pop("Wakes")
        for wakes_item_data in _wakes:
            wakes_item = DeskEntry.from_dict(wakes_item_data)

            wakes.append(wakes_item)

        reports = []
        _reports = d.pop("Reports")
        for reports_item_data in _reports:
            reports_item = DeskEntry.from_dict(reports_item_data)

            reports.append(reports_item)

        truncated = cast(list[str], d.pop("Truncated"))

        built_utc = datetime.datetime.fromisoformat(d.pop("BuiltUtc"))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_last_brief(data: object) -> DeskEntry | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                last_brief_type_0 = DeskEntry.from_dict(data)

                return last_brief_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DeskEntry | None | Unset, data)

        last_brief = _parse_last_brief(d.pop("LastBrief", UNSET))

        desk = cls(
            employee_id=employee_id,
            tenant_id=tenant_id,
            name=name,
            health=health,
            health_reasons=health_reasons,
            objectives=objectives,
            team=team,
            work=work,
            proposals=proposals,
            escalations=escalations,
            freezes=freezes,
            wakes=wakes,
            reports=reports,
            truncated=truncated,
            built_utc=built_utc,
            title=title,
            last_brief=last_brief,
        )

        desk.additional_properties = d
        return desk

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
