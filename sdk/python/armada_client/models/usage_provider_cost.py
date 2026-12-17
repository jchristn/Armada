from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.usage_cost import UsageCost


T = TypeVar("T", bound="UsageProviderCost")

_WIRE_NAMES = camel_names(
    "Provider",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "Cost",
    "EstimatedCost",
)


@_attrs_define
class UsageProviderCost:
    """
    Attributes:
        provider (str):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        cost (UsageCost):
        estimated_cost (float | None | Unset):
    """

    provider: str
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    cost: UsageCost
    estimated_cost: float | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        provider = self.provider

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        cost = self.cost.to_dict()

        estimated_cost: float | None | Unset
        if isinstance(self.estimated_cost, Unset):
            estimated_cost = UNSET
        else:
            estimated_cost = self.estimated_cost

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Provider": provider,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "Cost": cost,
            }
        )
        if estimated_cost is not UNSET:
            field_dict["EstimatedCost"] = estimated_cost

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.usage_cost import UsageCost  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        provider = d.pop("Provider")

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        cost = UsageCost.from_dict(d.pop("Cost"))

        def _parse_estimated_cost(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        estimated_cost = _parse_estimated_cost(d.pop("EstimatedCost", UNSET))

        usage_provider_cost = cls(
            provider=provider,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            cost=cost,
            estimated_cost=estimated_cost,
        )

        usage_provider_cost.additional_properties = d
        return usage_provider_cost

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
