from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.insight_bucket_enum import InsightBucketEnum
from ..models.insight_view_enum import InsightViewEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.insight_comparison import InsightComparison
    from ..models.insight_period import InsightPeriod
    from ..models.insight_scope import InsightScope
    from ..models.insight_table import InsightTable
    from ..models.insights_report_values import InsightsReportValues


T = TypeVar("T", bound="InsightsReport")

_WIRE_NAMES = camel_names(
    "View",
    "Period",
    "Previous",
    "Bucket",
    "TimeZone",
    "Scope",
    "GeneratedUtc",
    "Values",
    "Comparisons",
    "Tables",
    "Notes",
    "RolledUtc",
    "FirstRolledDay",
)


@_attrs_define
class InsightsReport:
    """
    Attributes:
        view (InsightViewEnum):
        period (InsightPeriod):
        previous (InsightPeriod):
        bucket (InsightBucketEnum):
        time_zone (str):
        scope (InsightScope):
        generated_utc (datetime.datetime):
        values (InsightsReportValues):
        comparisons (list[InsightComparison]):
        tables (list[InsightTable]):
        notes (list[str]):
        rolled_utc (datetime.datetime | None | Unset):
        first_rolled_day (None | str | Unset):
    """

    view: InsightViewEnum
    period: InsightPeriod
    previous: InsightPeriod
    bucket: InsightBucketEnum
    time_zone: str
    scope: InsightScope
    generated_utc: datetime.datetime
    values: InsightsReportValues
    comparisons: list[InsightComparison]
    tables: list[InsightTable]
    notes: list[str]
    rolled_utc: datetime.datetime | None | Unset = UNSET
    first_rolled_day: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        view = self.view.value

        period = self.period.to_dict()

        previous = self.previous.to_dict()

        bucket = self.bucket.value

        time_zone = self.time_zone

        scope = self.scope.to_dict()

        generated_utc = utc_text(self.generated_utc)

        values = self.values.to_dict()

        comparisons = []
        for comparisons_item_data in self.comparisons:
            comparisons_item = comparisons_item_data.to_dict()
            comparisons.append(comparisons_item)

        tables = []
        for tables_item_data in self.tables:
            tables_item = tables_item_data.to_dict()
            tables.append(tables_item)

        notes = self.notes

        rolled_utc: None | str | Unset
        if isinstance(self.rolled_utc, Unset):
            rolled_utc = UNSET
        elif isinstance(self.rolled_utc, datetime.datetime):
            rolled_utc = utc_text(self.rolled_utc)
        else:
            rolled_utc = self.rolled_utc

        first_rolled_day: None | str | Unset
        if isinstance(self.first_rolled_day, Unset):
            first_rolled_day = UNSET
        else:
            first_rolled_day = self.first_rolled_day

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "View": view,
                "Period": period,
                "Previous": previous,
                "Bucket": bucket,
                "TimeZone": time_zone,
                "Scope": scope,
                "GeneratedUtc": generated_utc,
                "Values": values,
                "Comparisons": comparisons,
                "Tables": tables,
                "Notes": notes,
            }
        )
        if rolled_utc is not UNSET:
            field_dict["RolledUtc"] = rolled_utc
        if first_rolled_day is not UNSET:
            field_dict["FirstRolledDay"] = first_rolled_day

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.insight_comparison import InsightComparison  # noqa: PLC0415
        from ..models.insight_period import InsightPeriod  # noqa: PLC0415
        from ..models.insight_scope import InsightScope  # noqa: PLC0415
        from ..models.insight_table import InsightTable  # noqa: PLC0415
        from ..models.insights_report_values import InsightsReportValues  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        view = InsightViewEnum(d.pop("View"))

        period = InsightPeriod.from_dict(d.pop("Period"))

        previous = InsightPeriod.from_dict(d.pop("Previous"))

        bucket = InsightBucketEnum(d.pop("Bucket"))

        time_zone = d.pop("TimeZone")

        scope = InsightScope.from_dict(d.pop("Scope"))

        generated_utc = datetime.datetime.fromisoformat(d.pop("GeneratedUtc"))

        values = InsightsReportValues.from_dict(d.pop("Values"))

        comparisons = []
        _comparisons = d.pop("Comparisons")
        for comparisons_item_data in _comparisons:
            comparisons_item = InsightComparison.from_dict(comparisons_item_data)

            comparisons.append(comparisons_item)

        tables = []
        _tables = d.pop("Tables")
        for tables_item_data in _tables:
            tables_item = InsightTable.from_dict(tables_item_data)

            tables.append(tables_item)

        notes = cast(list[str], d.pop("Notes"))

        def _parse_rolled_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                rolled_utc_type_0 = datetime.datetime.fromisoformat(data)

                return rolled_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        rolled_utc = _parse_rolled_utc(d.pop("RolledUtc", UNSET))

        def _parse_first_rolled_day(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        first_rolled_day = _parse_first_rolled_day(d.pop("FirstRolledDay", UNSET))

        insights_report = cls(
            view=view,
            period=period,
            previous=previous,
            bucket=bucket,
            time_zone=time_zone,
            scope=scope,
            generated_utc=generated_utc,
            values=values,
            comparisons=comparisons,
            tables=tables,
            notes=notes,
            rolled_utc=rolled_utc,
            first_rolled_day=first_rolled_day,
        )

        insights_report.additional_properties = d
        return insights_report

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
