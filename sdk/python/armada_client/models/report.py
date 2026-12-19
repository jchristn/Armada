from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.report_audience_enum import ReportAudienceEnum
from ..models.report_health_enum import ReportHealthEnum
from ..models.report_kind_enum import ReportKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.report_metric import ReportMetric


T = TypeVar("T", bound="Report")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "EmployeeId",
    "Kind",
    "Health",
    "Audience",
    "Title",
    "Metrics",
    "Issues",
    "Decisions",
    "CreatedUtc",
    "EmployeeName",
    "Body",
    "Locale",
    "LineageId",
    "TurnId",
    "WakeId",
    "PeriodStartUtc",
)


@_attrs_define
class Report:
    """
    Attributes:
        id (str):
        tenant_id (str):
        employee_id (str):
        kind (ReportKindEnum):
        health (ReportHealthEnum):
        audience (ReportAudienceEnum):
        title (str):
        metrics (list[ReportMetric]):
        issues (list[str]):
        decisions (list[str]):
        created_utc (datetime.datetime):
        employee_name (None | str | Unset):
        body (None | str | Unset):
        locale (None | str | Unset):
        lineage_id (None | str | Unset):
        turn_id (None | str | Unset):
        wake_id (None | str | Unset):
        period_start_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    employee_id: str
    kind: ReportKindEnum
    health: ReportHealthEnum
    audience: ReportAudienceEnum
    title: str
    metrics: list[ReportMetric]
    issues: list[str]
    decisions: list[str]
    created_utc: datetime.datetime
    employee_name: None | str | Unset = UNSET
    body: None | str | Unset = UNSET
    locale: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    wake_id: None | str | Unset = UNSET
    period_start_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        employee_id = self.employee_id

        kind = self.kind.value

        health = self.health.value

        audience = self.audience.value

        title = self.title

        metrics = []
        for metrics_item_data in self.metrics:
            metrics_item = metrics_item_data.to_dict()
            metrics.append(metrics_item)

        issues = self.issues

        decisions = self.decisions

        created_utc = utc_text(self.created_utc)

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        body: None | str | Unset
        if isinstance(self.body, Unset):
            body = UNSET
        else:
            body = self.body

        locale: None | str | Unset
        if isinstance(self.locale, Unset):
            locale = UNSET
        else:
            locale = self.locale

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        wake_id: None | str | Unset
        if isinstance(self.wake_id, Unset):
            wake_id = UNSET
        else:
            wake_id = self.wake_id

        period_start_utc: None | str | Unset
        if isinstance(self.period_start_utc, Unset):
            period_start_utc = UNSET
        elif isinstance(self.period_start_utc, datetime.datetime):
            period_start_utc = utc_text(self.period_start_utc)
        else:
            period_start_utc = self.period_start_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "EmployeeId": employee_id,
                "Kind": kind,
                "Health": health,
                "Audience": audience,
                "Title": title,
                "Metrics": metrics,
                "Issues": issues,
                "Decisions": decisions,
                "CreatedUtc": created_utc,
            }
        )
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if body is not UNSET:
            field_dict["Body"] = body
        if locale is not UNSET:
            field_dict["Locale"] = locale
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if wake_id is not UNSET:
            field_dict["WakeId"] = wake_id
        if period_start_utc is not UNSET:
            field_dict["PeriodStartUtc"] = period_start_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.report_metric import ReportMetric  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        employee_id = d.pop("EmployeeId")

        kind = ReportKindEnum(d.pop("Kind"))

        health = ReportHealthEnum(d.pop("Health"))

        audience = ReportAudienceEnum(d.pop("Audience"))

        title = d.pop("Title")

        metrics = []
        _metrics = d.pop("Metrics")
        for metrics_item_data in _metrics:
            metrics_item = ReportMetric.from_dict(metrics_item_data)

            metrics.append(metrics_item)

        issues = cast(list[str], d.pop("Issues"))

        decisions = cast(list[str], d.pop("Decisions"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_body(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        body = _parse_body(d.pop("Body", UNSET))

        def _parse_locale(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        locale = _parse_locale(d.pop("Locale", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_wake_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        wake_id = _parse_wake_id(d.pop("WakeId", UNSET))

        def _parse_period_start_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                period_start_utc_type_0 = datetime.datetime.fromisoformat(data)

                return period_start_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        period_start_utc = _parse_period_start_utc(d.pop("PeriodStartUtc", UNSET))

        report = cls(
            id=id,
            tenant_id=tenant_id,
            employee_id=employee_id,
            kind=kind,
            health=health,
            audience=audience,
            title=title,
            metrics=metrics,
            issues=issues,
            decisions=decisions,
            created_utc=created_utc,
            employee_name=employee_name,
            body=body,
            locale=locale,
            lineage_id=lineage_id,
            turn_id=turn_id,
            wake_id=wake_id,
            period_start_utc=period_start_utc,
        )

        report.additional_properties = d
        return report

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
