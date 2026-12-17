from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.usage_coverage import UsageCoverage
    from ..models.usage_pricing_attribution import UsagePricingAttribution
    from ..models.usage_query import UsageQuery
    from ..models.usage_series import UsageSeries


T = TypeVar("T", bound="UsageSeriesResult")

_WIRE_NAMES = camel_names(
    "FromUtc",
    "ToUtc",
    "BucketMinutes",
    "Resolution",
    "GroupBy",
    "Series",
    "Coverage",
    "DrilldownFilters",
    "Pricing",
)


@_attrs_define
class UsageSeriesResult:
    """
    Attributes:
        from_utc (datetime.datetime):
        to_utc (datetime.datetime):
        bucket_minutes (int):
        resolution (str):
        group_by (str):
        series (list[UsageSeries]):
        coverage (UsageCoverage):
        drilldown_filters (None | Unset | UsageQuery):
        pricing (None | Unset | UsagePricingAttribution):
    """

    from_utc: datetime.datetime
    to_utc: datetime.datetime
    bucket_minutes: int
    resolution: str
    group_by: str
    series: list[UsageSeries]
    coverage: UsageCoverage
    drilldown_filters: None | Unset | UsageQuery = UNSET
    pricing: None | Unset | UsagePricingAttribution = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.usage_pricing_attribution import UsagePricingAttribution  # noqa: PLC0415
        from ..models.usage_query import UsageQuery  # noqa: PLC0415

        from_utc = utc_text(self.from_utc)

        to_utc = utc_text(self.to_utc)

        bucket_minutes = self.bucket_minutes

        resolution = self.resolution

        group_by = self.group_by

        series = []
        for series_item_data in self.series:
            series_item = series_item_data.to_dict()
            series.append(series_item)

        coverage = self.coverage.to_dict()

        drilldown_filters: dict[str, Any] | None | Unset
        if isinstance(self.drilldown_filters, Unset):
            drilldown_filters = UNSET
        elif isinstance(self.drilldown_filters, UsageQuery):
            drilldown_filters = self.drilldown_filters.to_dict()
        else:
            drilldown_filters = self.drilldown_filters

        pricing: dict[str, Any] | None | Unset
        if isinstance(self.pricing, Unset):
            pricing = UNSET
        elif isinstance(self.pricing, UsagePricingAttribution):
            pricing = self.pricing.to_dict()
        else:
            pricing = self.pricing

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "FromUtc": from_utc,
                "ToUtc": to_utc,
                "BucketMinutes": bucket_minutes,
                "Resolution": resolution,
                "GroupBy": group_by,
                "Series": series,
                "Coverage": coverage,
            }
        )
        if drilldown_filters is not UNSET:
            field_dict["DrilldownFilters"] = drilldown_filters
        if pricing is not UNSET:
            field_dict["Pricing"] = pricing

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.usage_coverage import UsageCoverage  # noqa: PLC0415
        from ..models.usage_pricing_attribution import UsagePricingAttribution  # noqa: PLC0415
        from ..models.usage_query import UsageQuery  # noqa: PLC0415
        from ..models.usage_series import UsageSeries  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        from_utc = datetime.datetime.fromisoformat(d.pop("FromUtc"))

        to_utc = datetime.datetime.fromisoformat(d.pop("ToUtc"))

        bucket_minutes = d.pop("BucketMinutes")

        resolution = d.pop("Resolution")

        group_by = d.pop("GroupBy")

        series = []
        _series = d.pop("Series")
        for series_item_data in _series:
            series_item = UsageSeries.from_dict(series_item_data)

            series.append(series_item)

        coverage = UsageCoverage.from_dict(d.pop("Coverage"))

        def _parse_drilldown_filters(data: object) -> None | Unset | UsageQuery:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                drilldown_filters_type_0 = UsageQuery.from_dict(data)

                return drilldown_filters_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageQuery, data)

        drilldown_filters = _parse_drilldown_filters(d.pop("DrilldownFilters", UNSET))

        def _parse_pricing(data: object) -> None | Unset | UsagePricingAttribution:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                pricing_type_0 = UsagePricingAttribution.from_dict(data)

                return pricing_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsagePricingAttribution, data)

        pricing = _parse_pricing(d.pop("Pricing", UNSET))

        usage_series_result = cls(
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            resolution=resolution,
            group_by=group_by,
            series=series,
            coverage=coverage,
            drilldown_filters=drilldown_filters,
            pricing=pricing,
        )

        usage_series_result.additional_properties = d
        return usage_series_result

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
