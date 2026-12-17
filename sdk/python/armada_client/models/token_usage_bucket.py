from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.token_usage_model_breakdown import TokenUsageModelBreakdown
    from ..models.usage_cost import UsageCost


T = TypeVar("T", bound="TokenUsageBucket")

_WIRE_NAMES = camel_names(
    "BucketStartUtc",
    "BucketEndUtc",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "Models",
    "OtherModelCount",
    "OtherModels",
    "EstimatedCost",
    "Cost",
)


@_attrs_define
class TokenUsageBucket:
    """
    Attributes:
        bucket_start_utc (datetime.datetime):
        bucket_end_utc (datetime.datetime):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        models (list[TokenUsageModelBreakdown]):
        other_model_count (int):
        other_models (None | TokenUsageModelBreakdown | Unset):
        estimated_cost (float | None | Unset):
        cost (None | Unset | UsageCost):
    """

    bucket_start_utc: datetime.datetime
    bucket_end_utc: datetime.datetime
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    models: list[TokenUsageModelBreakdown]
    other_model_count: int
    other_models: None | TokenUsageModelBreakdown | Unset = UNSET
    estimated_cost: float | None | Unset = UNSET
    cost: None | Unset | UsageCost = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.token_usage_model_breakdown import TokenUsageModelBreakdown  # noqa: PLC0415
        from ..models.usage_cost import UsageCost  # noqa: PLC0415

        bucket_start_utc = utc_text(self.bucket_start_utc)

        bucket_end_utc = utc_text(self.bucket_end_utc)

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        models = []
        for models_item_data in self.models:
            models_item = models_item_data.to_dict()
            models.append(models_item)

        other_model_count = self.other_model_count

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BucketStartUtc": bucket_start_utc,
                "BucketEndUtc": bucket_end_utc,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "Models": models,
                "OtherModelCount": other_model_count,
            }
        )
        if other_models is not UNSET:
            field_dict["OtherModels"] = other_models
        if estimated_cost is not UNSET:
            field_dict["EstimatedCost"] = estimated_cost
        if cost is not UNSET:
            field_dict["Cost"] = cost

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.token_usage_model_breakdown import TokenUsageModelBreakdown  # noqa: PLC0415
        from ..models.usage_cost import UsageCost  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        bucket_start_utc = datetime.datetime.fromisoformat(d.pop("BucketStartUtc"))

        bucket_end_utc = datetime.datetime.fromisoformat(d.pop("BucketEndUtc"))

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        models = []
        _models = d.pop("Models")
        for models_item_data in _models:
            models_item = TokenUsageModelBreakdown.from_dict(models_item_data)

            models.append(models_item)

        other_model_count = d.pop("OtherModelCount")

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

        token_usage_bucket = cls(
            bucket_start_utc=bucket_start_utc,
            bucket_end_utc=bucket_end_utc,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            models=models,
            other_model_count=other_model_count,
            other_models=other_models,
            estimated_cost=estimated_cost,
            cost=cost,
        )

        token_usage_bucket.additional_properties = d
        return token_usage_bucket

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
