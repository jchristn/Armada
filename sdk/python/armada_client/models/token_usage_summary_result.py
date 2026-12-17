from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.token_usage_bucket import TokenUsageBucket
    from ..models.token_usage_model_breakdown import TokenUsageModelBreakdown
    from ..models.usage_cost import UsageCost
    from ..models.usage_pricing_attribution import UsagePricingAttribution
    from ..models.usage_provider_cost import UsageProviderCost


T = TypeVar("T", bound="TokenUsageSummaryResult")

_WIRE_NAMES = camel_names(
    "BucketMinutes",
    "RecordCount",
    "EstimatedCount",
    "SyntheticCount",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "ModelLimit",
    "ModelCount",
    "OtherModelCount",
    "Buckets",
    "ByModel",
    "FromUtc",
    "ToUtc",
    "OtherModels",
    "EstimatedCost",
    "Cost",
    "CostByProvider",
    "Pricing",
)


@_attrs_define
class TokenUsageSummaryResult:
    """
    Attributes:
        bucket_minutes (float):
        record_count (int):
        estimated_count (int):
        synthetic_count (int):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        model_limit (int):
        model_count (int):
        other_model_count (int):
        buckets (list[TokenUsageBucket]):
        by_model (list[TokenUsageModelBreakdown]):
        from_utc (datetime.datetime | None | Unset):
        to_utc (datetime.datetime | None | Unset):
        other_models (None | TokenUsageModelBreakdown | Unset):
        estimated_cost (float | None | Unset):
        cost (None | Unset | UsageCost):
        cost_by_provider (list[UsageProviderCost] | None | Unset):
        pricing (None | Unset | UsagePricingAttribution):
    """

    bucket_minutes: float
    record_count: int
    estimated_count: int
    synthetic_count: int
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    model_limit: int
    model_count: int
    other_model_count: int
    buckets: list[TokenUsageBucket]
    by_model: list[TokenUsageModelBreakdown]
    from_utc: datetime.datetime | None | Unset = UNSET
    to_utc: datetime.datetime | None | Unset = UNSET
    other_models: None | TokenUsageModelBreakdown | Unset = UNSET
    estimated_cost: float | None | Unset = UNSET
    cost: None | Unset | UsageCost = UNSET
    cost_by_provider: list[UsageProviderCost] | None | Unset = UNSET
    pricing: None | Unset | UsagePricingAttribution = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.token_usage_model_breakdown import TokenUsageModelBreakdown  # noqa: PLC0415
        from ..models.usage_cost import UsageCost  # noqa: PLC0415
        from ..models.usage_pricing_attribution import UsagePricingAttribution  # noqa: PLC0415

        bucket_minutes = self.bucket_minutes

        record_count = self.record_count

        estimated_count = self.estimated_count

        synthetic_count = self.synthetic_count

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        model_limit = self.model_limit

        model_count = self.model_count

        other_model_count = self.other_model_count

        buckets = []
        for buckets_item_data in self.buckets:
            buckets_item = buckets_item_data.to_dict()
            buckets.append(buckets_item)

        by_model = []
        for by_model_item_data in self.by_model:
            by_model_item = by_model_item_data.to_dict()
            by_model.append(by_model_item)

        from_utc: None | str | Unset
        if isinstance(self.from_utc, Unset):
            from_utc = UNSET
        elif isinstance(self.from_utc, datetime.datetime):
            from_utc = utc_text(self.from_utc)
        else:
            from_utc = self.from_utc

        to_utc: None | str | Unset
        if isinstance(self.to_utc, Unset):
            to_utc = UNSET
        elif isinstance(self.to_utc, datetime.datetime):
            to_utc = utc_text(self.to_utc)
        else:
            to_utc = self.to_utc

        other_models: dict[str, Any] | None | Unset
        if isinstance(self.other_models, Unset):
            other_models = UNSET
        elif isinstance(self.other_models, TokenUsageModelBreakdown):
            other_models = self.other_models.to_dict()
        else:
            other_models = self.other_models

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

        cost_by_provider: list[dict[str, Any]] | None | Unset
        if isinstance(self.cost_by_provider, Unset):
            cost_by_provider = UNSET
        elif isinstance(self.cost_by_provider, list):
            cost_by_provider = []
            for cost_by_provider_type_0_item_data in self.cost_by_provider:
                cost_by_provider_type_0_item = cost_by_provider_type_0_item_data.to_dict()
                cost_by_provider.append(cost_by_provider_type_0_item)

        else:
            cost_by_provider = self.cost_by_provider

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
                "BucketMinutes": bucket_minutes,
                "RecordCount": record_count,
                "EstimatedCount": estimated_count,
                "SyntheticCount": synthetic_count,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "ModelLimit": model_limit,
                "ModelCount": model_count,
                "OtherModelCount": other_model_count,
                "Buckets": buckets,
                "ByModel": by_model,
            }
        )
        if from_utc is not UNSET:
            field_dict["FromUtc"] = from_utc
        if to_utc is not UNSET:
            field_dict["ToUtc"] = to_utc
        if other_models is not UNSET:
            field_dict["OtherModels"] = other_models
        if estimated_cost is not UNSET:
            field_dict["EstimatedCost"] = estimated_cost
        if cost is not UNSET:
            field_dict["Cost"] = cost
        if cost_by_provider is not UNSET:
            field_dict["CostByProvider"] = cost_by_provider
        if pricing is not UNSET:
            field_dict["Pricing"] = pricing

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.token_usage_bucket import TokenUsageBucket  # noqa: PLC0415
        from ..models.token_usage_model_breakdown import TokenUsageModelBreakdown  # noqa: PLC0415
        from ..models.usage_cost import UsageCost  # noqa: PLC0415
        from ..models.usage_pricing_attribution import UsagePricingAttribution  # noqa: PLC0415
        from ..models.usage_provider_cost import UsageProviderCost  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        bucket_minutes = d.pop("BucketMinutes")

        record_count = d.pop("RecordCount")

        estimated_count = d.pop("EstimatedCount")

        synthetic_count = d.pop("SyntheticCount")

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        model_limit = d.pop("ModelLimit")

        model_count = d.pop("ModelCount")

        other_model_count = d.pop("OtherModelCount")

        buckets = []
        _buckets = d.pop("Buckets")
        for buckets_item_data in _buckets:
            buckets_item = TokenUsageBucket.from_dict(buckets_item_data)

            buckets.append(buckets_item)

        by_model = []
        _by_model = d.pop("ByModel")
        for by_model_item_data in _by_model:
            by_model_item = TokenUsageModelBreakdown.from_dict(by_model_item_data)

            by_model.append(by_model_item)

        def _parse_from_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                from_utc_type_0 = datetime.datetime.fromisoformat(data)

                return from_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        from_utc = _parse_from_utc(d.pop("FromUtc", UNSET))

        def _parse_to_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                to_utc_type_0 = datetime.datetime.fromisoformat(data)

                return to_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        to_utc = _parse_to_utc(d.pop("ToUtc", UNSET))

        def _parse_other_models(data: object) -> None | TokenUsageModelBreakdown | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                other_models_type_0 = TokenUsageModelBreakdown.from_dict(data)

                return other_models_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TokenUsageModelBreakdown | Unset, data)

        other_models = _parse_other_models(d.pop("OtherModels", UNSET))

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

        def _parse_cost_by_provider(data: object) -> list[UsageProviderCost] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                cost_by_provider_type_0 = []
                _cost_by_provider_type_0 = data
                for cost_by_provider_type_0_item_data in _cost_by_provider_type_0:
                    cost_by_provider_type_0_item = UsageProviderCost.from_dict(cost_by_provider_type_0_item_data)

                    cost_by_provider_type_0.append(cost_by_provider_type_0_item)

                return cost_by_provider_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[UsageProviderCost] | None | Unset, data)

        cost_by_provider = _parse_cost_by_provider(d.pop("CostByProvider", UNSET))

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

        token_usage_summary_result = cls(
            bucket_minutes=bucket_minutes,
            record_count=record_count,
            estimated_count=estimated_count,
            synthetic_count=synthetic_count,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            model_limit=model_limit,
            model_count=model_count,
            other_model_count=other_model_count,
            buckets=buckets,
            by_model=by_model,
            from_utc=from_utc,
            to_utc=to_utc,
            other_models=other_models,
            estimated_cost=estimated_cost,
            cost=cost,
            cost_by_provider=cost_by_provider,
            pricing=pricing,
        )

        token_usage_summary_result.additional_properties = d
        return token_usage_summary_result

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
