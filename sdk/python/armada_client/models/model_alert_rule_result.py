from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.model_alert_rule_enum import ModelAlertRuleEnum
from ..models.model_alert_rule_state_enum import ModelAlertRuleStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelAlertRuleResult")

_WIRE_NAMES = camel_names(
    "Rule",
    "State",
    "Minimum",
    "Count",
    "Of",
    "Value",
    "Lower",
    "Upper",
    "Threshold",
    "Median",
    "MedianOf",
    "Reason",
)


@_attrs_define
class ModelAlertRuleResult:
    """
    Attributes:
        rule (ModelAlertRuleEnum):
        state (ModelAlertRuleStateEnum):
        minimum (int):
        count (int | None | Unset):
        of (int | None | Unset):
        value (float | None | Unset):
        lower (float | None | Unset):
        upper (float | None | Unset):
        threshold (float | None | Unset):
        median (float | None | Unset):
        median_of (int | None | Unset):
        reason (None | str | Unset):
    """

    rule: ModelAlertRuleEnum
    state: ModelAlertRuleStateEnum
    minimum: int
    count: int | None | Unset = UNSET
    of: int | None | Unset = UNSET
    value: float | None | Unset = UNSET
    lower: float | None | Unset = UNSET
    upper: float | None | Unset = UNSET
    threshold: float | None | Unset = UNSET
    median: float | None | Unset = UNSET
    median_of: int | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rule = self.rule.value

        state = self.state.value

        minimum = self.minimum

        count: int | None | Unset
        if isinstance(self.count, Unset):
            count = UNSET
        else:
            count = self.count

        of: int | None | Unset
        if isinstance(self.of, Unset):
            of = UNSET
        else:
            of = self.of

        value: float | None | Unset
        if isinstance(self.value, Unset):
            value = UNSET
        else:
            value = self.value

        lower: float | None | Unset
        if isinstance(self.lower, Unset):
            lower = UNSET
        else:
            lower = self.lower

        upper: float | None | Unset
        if isinstance(self.upper, Unset):
            upper = UNSET
        else:
            upper = self.upper

        threshold: float | None | Unset
        if isinstance(self.threshold, Unset):
            threshold = UNSET
        else:
            threshold = self.threshold

        median: float | None | Unset
        if isinstance(self.median, Unset):
            median = UNSET
        else:
            median = self.median

        median_of: int | None | Unset
        if isinstance(self.median_of, Unset):
            median_of = UNSET
        else:
            median_of = self.median_of

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Rule": rule,
                "State": state,
                "Minimum": minimum,
            }
        )
        if count is not UNSET:
            field_dict["Count"] = count
        if of is not UNSET:
            field_dict["Of"] = of
        if value is not UNSET:
            field_dict["Value"] = value
        if lower is not UNSET:
            field_dict["Lower"] = lower
        if upper is not UNSET:
            field_dict["Upper"] = upper
        if threshold is not UNSET:
            field_dict["Threshold"] = threshold
        if median is not UNSET:
            field_dict["Median"] = median
        if median_of is not UNSET:
            field_dict["MedianOf"] = median_of
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rule = ModelAlertRuleEnum(d.pop("Rule"))

        state = ModelAlertRuleStateEnum(d.pop("State"))

        minimum = d.pop("Minimum")

        def _parse_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        count = _parse_count(d.pop("Count", UNSET))

        def _parse_of(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        of = _parse_of(d.pop("Of", UNSET))

        def _parse_value(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        value = _parse_value(d.pop("Value", UNSET))

        def _parse_lower(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        lower = _parse_lower(d.pop("Lower", UNSET))

        def _parse_upper(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        upper = _parse_upper(d.pop("Upper", UNSET))

        def _parse_threshold(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        threshold = _parse_threshold(d.pop("Threshold", UNSET))

        def _parse_median(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        median = _parse_median(d.pop("Median", UNSET))

        def _parse_median_of(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        median_of = _parse_median_of(d.pop("MedianOf", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        model_alert_rule_result = cls(
            rule=rule,
            state=state,
            minimum=minimum,
            count=count,
            of=of,
            value=value,
            lower=lower,
            upper=upper,
            threshold=threshold,
            median=median,
            median_of=median_of,
            reason=reason,
        )

        model_alert_rule_result.additional_properties = d
        return model_alert_rule_result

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
