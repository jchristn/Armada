from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_config_source_enum import BlackBoxConfigSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_action import BlackBoxAction


T = TypeVar("T", bound="BlackBoxConfigRecommendation")

_WIRE_NAMES = camel_names(
    "Id",
    "Setting",
    "Scope",
    "CurrentValue",
    "SuggestedValue",
    "Rationale",
    "RuleId",
    "HowToApply",
    "ApplyAction",
)


@_attrs_define
class BlackBoxConfigRecommendation:
    """
    Attributes:
        id (str):
        setting (str):
        scope (BlackBoxConfigSourceEnum):
        current_value (None | str | Unset):
        suggested_value (None | str | Unset):
        rationale (None | str | Unset):
        rule_id (None | str | Unset):
        how_to_apply (None | str | Unset):
        apply_action (BlackBoxAction | None | Unset):
    """

    id: str
    setting: str
    scope: BlackBoxConfigSourceEnum
    current_value: None | str | Unset = UNSET
    suggested_value: None | str | Unset = UNSET
    rationale: None | str | Unset = UNSET
    rule_id: None | str | Unset = UNSET
    how_to_apply: None | str | Unset = UNSET
    apply_action: BlackBoxAction | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_action import BlackBoxAction  # noqa: PLC0415

        id = self.id

        setting = self.setting

        scope = self.scope.value

        current_value: None | str | Unset
        if isinstance(self.current_value, Unset):
            current_value = UNSET
        else:
            current_value = self.current_value

        suggested_value: None | str | Unset
        if isinstance(self.suggested_value, Unset):
            suggested_value = UNSET
        else:
            suggested_value = self.suggested_value

        rationale: None | str | Unset
        if isinstance(self.rationale, Unset):
            rationale = UNSET
        else:
            rationale = self.rationale

        rule_id: None | str | Unset
        if isinstance(self.rule_id, Unset):
            rule_id = UNSET
        else:
            rule_id = self.rule_id

        how_to_apply: None | str | Unset
        if isinstance(self.how_to_apply, Unset):
            how_to_apply = UNSET
        else:
            how_to_apply = self.how_to_apply

        apply_action: dict[str, Any] | None | Unset
        if isinstance(self.apply_action, Unset):
            apply_action = UNSET
        elif isinstance(self.apply_action, BlackBoxAction):
            apply_action = self.apply_action.to_dict()
        else:
            apply_action = self.apply_action

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Setting": setting,
                "Scope": scope,
            }
        )
        if current_value is not UNSET:
            field_dict["CurrentValue"] = current_value
        if suggested_value is not UNSET:
            field_dict["SuggestedValue"] = suggested_value
        if rationale is not UNSET:
            field_dict["Rationale"] = rationale
        if rule_id is not UNSET:
            field_dict["RuleId"] = rule_id
        if how_to_apply is not UNSET:
            field_dict["HowToApply"] = how_to_apply
        if apply_action is not UNSET:
            field_dict["ApplyAction"] = apply_action

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_action import BlackBoxAction  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        setting = d.pop("Setting")

        scope = BlackBoxConfigSourceEnum(d.pop("Scope"))

        def _parse_current_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_value = _parse_current_value(d.pop("CurrentValue", UNSET))

        def _parse_suggested_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggested_value = _parse_suggested_value(d.pop("SuggestedValue", UNSET))

        def _parse_rationale(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rationale = _parse_rationale(d.pop("Rationale", UNSET))

        def _parse_rule_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rule_id = _parse_rule_id(d.pop("RuleId", UNSET))

        def _parse_how_to_apply(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        how_to_apply = _parse_how_to_apply(d.pop("HowToApply", UNSET))

        def _parse_apply_action(data: object) -> BlackBoxAction | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                apply_action_type_0 = BlackBoxAction.from_dict(data)

                return apply_action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxAction | None | Unset, data)

        apply_action = _parse_apply_action(d.pop("ApplyAction", UNSET))

        black_box_config_recommendation = cls(
            id=id,
            setting=setting,
            scope=scope,
            current_value=current_value,
            suggested_value=suggested_value,
            rationale=rationale,
            rule_id=rule_id,
            how_to_apply=how_to_apply,
            apply_action=apply_action,
        )

        black_box_config_recommendation.additional_properties = d
        return black_box_config_recommendation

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
