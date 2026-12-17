from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.usage_cost import UsageCost


T = TypeVar("T", bound="UsageSeriesPoint")

_WIRE_NAMES = camel_names(
    "BucketStartUtc",
    "BucketEndUtc",
    "ObservationCount",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "Estimated",
    "LastPercent",
    "MinPercent",
    "MaxPercent",
    "MeanPercent",
    "LastResetUtc",
    "ObservedUtc",
    "ObservationAgeSeconds",
    "Status",
    "ReportedCost",
    "CostCurrency",
    "EstimatedCost",
    "Cost",
)


@_attrs_define
class UsageSeriesPoint:
    """
    Attributes:
        bucket_start_utc (datetime.datetime):
        bucket_end_utc (datetime.datetime):
        observation_count (int):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        estimated (bool):
        last_percent (float | None | Unset):
        min_percent (float | None | Unset):
        max_percent (float | None | Unset):
        mean_percent (float | None | Unset):
        last_reset_utc (datetime.datetime | None | Unset):
        observed_utc (datetime.datetime | None | Unset):
        observation_age_seconds (float | None | Unset):
        status (None | str | Unset):
        reported_cost (float | None | Unset):
        cost_currency (None | str | Unset):
        estimated_cost (float | None | Unset):
        cost (None | Unset | UsageCost):
    """

    bucket_start_utc: datetime.datetime
    bucket_end_utc: datetime.datetime
    observation_count: int
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    estimated: bool
    last_percent: float | None | Unset = UNSET
    min_percent: float | None | Unset = UNSET
    max_percent: float | None | Unset = UNSET
    mean_percent: float | None | Unset = UNSET
    last_reset_utc: datetime.datetime | None | Unset = UNSET
    observed_utc: datetime.datetime | None | Unset = UNSET
    observation_age_seconds: float | None | Unset = UNSET
    status: None | str | Unset = UNSET
    reported_cost: float | None | Unset = UNSET
    cost_currency: None | str | Unset = UNSET
    estimated_cost: float | None | Unset = UNSET
    cost: None | Unset | UsageCost = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.usage_cost import UsageCost  # noqa: PLC0415

        bucket_start_utc = utc_text(self.bucket_start_utc)

        bucket_end_utc = utc_text(self.bucket_end_utc)

        observation_count = self.observation_count

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        estimated = self.estimated

        last_percent: float | None | Unset
        if isinstance(self.last_percent, Unset):
            last_percent = UNSET
        else:
            last_percent = self.last_percent

        min_percent: float | None | Unset
        if isinstance(self.min_percent, Unset):
            min_percent = UNSET
        else:
            min_percent = self.min_percent

        max_percent: float | None | Unset
        if isinstance(self.max_percent, Unset):
            max_percent = UNSET
        else:
            max_percent = self.max_percent

        mean_percent: float | None | Unset
        if isinstance(self.mean_percent, Unset):
            mean_percent = UNSET
        else:
            mean_percent = self.mean_percent

        last_reset_utc: None | str | Unset
        if isinstance(self.last_reset_utc, Unset):
            last_reset_utc = UNSET
        elif isinstance(self.last_reset_utc, datetime.datetime):
            last_reset_utc = utc_text(self.last_reset_utc)
        else:
            last_reset_utc = self.last_reset_utc

        observed_utc: None | str | Unset
        if isinstance(self.observed_utc, Unset):
            observed_utc = UNSET
        elif isinstance(self.observed_utc, datetime.datetime):
            observed_utc = utc_text(self.observed_utc)
        else:
            observed_utc = self.observed_utc

        observation_age_seconds: float | None | Unset
        if isinstance(self.observation_age_seconds, Unset):
            observation_age_seconds = UNSET
        else:
            observation_age_seconds = self.observation_age_seconds

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        else:
            status = self.status

        reported_cost: float | None | Unset
        if isinstance(self.reported_cost, Unset):
            reported_cost = UNSET
        else:
            reported_cost = self.reported_cost

        cost_currency: None | str | Unset
        if isinstance(self.cost_currency, Unset):
            cost_currency = UNSET
        else:
            cost_currency = self.cost_currency

        estimated_cost: float | None | Unset
        if isinstance(self.estimated_cost, Unset):
            estimated_cost = UNSET
        else:
            estimated_cost = self.estimated_cost

        cost: dict[str, Any] | None | Unset
        if isinstance(self.cost, Unset):
            cost = UNSET
        elif isinstance(self.cost, UsageCost):
            cost = self.cost.to_dict()
        else:
            cost = self.cost

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BucketStartUtc": bucket_start_utc,
                "BucketEndUtc": bucket_end_utc,
                "ObservationCount": observation_count,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "Estimated": estimated,
            }
        )
        if last_percent is not UNSET:
            field_dict["LastPercent"] = last_percent
        if min_percent is not UNSET:
            field_dict["MinPercent"] = min_percent
        if max_percent is not UNSET:
            field_dict["MaxPercent"] = max_percent
        if mean_percent is not UNSET:
            field_dict["MeanPercent"] = mean_percent
        if last_reset_utc is not UNSET:
            field_dict["LastResetUtc"] = last_reset_utc
        if observed_utc is not UNSET:
            field_dict["ObservedUtc"] = observed_utc
        if observation_age_seconds is not UNSET:
            field_dict["ObservationAgeSeconds"] = observation_age_seconds
        if status is not UNSET:
            field_dict["Status"] = status
        if reported_cost is not UNSET:
            field_dict["ReportedCost"] = reported_cost
        if cost_currency is not UNSET:
            field_dict["CostCurrency"] = cost_currency
        if estimated_cost is not UNSET:
            field_dict["EstimatedCost"] = estimated_cost
        if cost is not UNSET:
            field_dict["Cost"] = cost

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.usage_cost import UsageCost  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        bucket_start_utc = datetime.datetime.fromisoformat(d.pop("BucketStartUtc"))

        bucket_end_utc = datetime.datetime.fromisoformat(d.pop("BucketEndUtc"))

        observation_count = d.pop("ObservationCount")

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        estimated = d.pop("Estimated")

        def _parse_last_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        last_percent = _parse_last_percent(d.pop("LastPercent", UNSET))

        def _parse_min_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        min_percent = _parse_min_percent(d.pop("MinPercent", UNSET))

        def _parse_max_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        max_percent = _parse_max_percent(d.pop("MaxPercent", UNSET))

        def _parse_mean_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        mean_percent = _parse_mean_percent(d.pop("MeanPercent", UNSET))

        def _parse_last_reset_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_reset_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_reset_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_reset_utc = _parse_last_reset_utc(d.pop("LastResetUtc", UNSET))

        def _parse_observed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                observed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return observed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        observed_utc = _parse_observed_utc(d.pop("ObservedUtc", UNSET))

        def _parse_observation_age_seconds(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        observation_age_seconds = _parse_observation_age_seconds(d.pop("ObservationAgeSeconds", UNSET))

        def _parse_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_reported_cost(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        reported_cost = _parse_reported_cost(d.pop("ReportedCost", UNSET))

        def _parse_cost_currency(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cost_currency = _parse_cost_currency(d.pop("CostCurrency", UNSET))

        def _parse_estimated_cost(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        estimated_cost = _parse_estimated_cost(d.pop("EstimatedCost", UNSET))

        def _parse_cost(data: object) -> None | Unset | UsageCost:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                cost_type_0 = UsageCost.from_dict(data)

                return cost_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageCost, data)

        cost = _parse_cost(d.pop("Cost", UNSET))

        usage_series_point = cls(
            bucket_start_utc=bucket_start_utc,
            bucket_end_utc=bucket_end_utc,
            observation_count=observation_count,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            estimated=estimated,
            last_percent=last_percent,
            min_percent=min_percent,
            max_percent=max_percent,
            mean_percent=mean_percent,
            last_reset_utc=last_reset_utc,
            observed_utc=observed_utc,
            observation_age_seconds=observation_age_seconds,
            status=status,
            reported_cost=reported_cost,
            cost_currency=cost_currency,
            estimated_cost=estimated_cost,
            cost=cost,
        )

        usage_series_point.additional_properties = d
        return usage_series_point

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
