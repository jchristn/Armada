from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.usage_cost import UsageCost


T = TypeVar("T", bound="MissionFlowUsage")

_WIRE_NAMES = camel_names(
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "Estimated",
    "Cost",
)


@_attrs_define
class MissionFlowUsage:
    """
    Attributes:
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        estimated (bool):
        cost (None | Unset | UsageCost):
    """

    input_tokens: int
    output_tokens: int
    cached_tokens: int
    estimated: bool
    cost: None | Unset | UsageCost = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.usage_cost import UsageCost  # noqa: PLC0415

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        estimated = self.estimated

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
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "Estimated": estimated,
            }
        )
        if cost is not UNSET:
            field_dict["Cost"] = cost

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.usage_cost import UsageCost  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        estimated = d.pop("Estimated")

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

        mission_flow_usage = cls(
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            estimated=estimated,
            cost=cost,
        )

        mission_flow_usage.additional_properties = d
        return mission_flow_usage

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
