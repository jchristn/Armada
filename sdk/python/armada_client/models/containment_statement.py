from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.containment_level_enum import ContainmentLevelEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.containment_statement_reason_params_type_0 import ContainmentStatementReasonParamsType0


T = TypeVar("T", bound="ContainmentStatement")

_WIRE_NAMES = camel_names(
    "Level",
    "Protects",
    "ProtectsKey",
    "Reason",
    "ReasonKey",
    "ReasonParams",
    "Recommendation",
    "RecommendationKey",
)


@_attrs_define
class ContainmentStatement:
    """
    Attributes:
        level (ContainmentLevelEnum):
        protects (str):
        protects_key (str):
        reason (str):
        reason_key (str):
        reason_params (ContainmentStatementReasonParamsType0 | None | Unset):
        recommendation (None | str | Unset):
        recommendation_key (None | str | Unset):
    """

    level: ContainmentLevelEnum
    protects: str
    protects_key: str
    reason: str
    reason_key: str
    reason_params: ContainmentStatementReasonParamsType0 | None | Unset = UNSET
    recommendation: None | str | Unset = UNSET
    recommendation_key: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.containment_statement_reason_params_type_0 import ContainmentStatementReasonParamsType0  # noqa: PLC0415

        level = self.level.value

        protects = self.protects

        protects_key = self.protects_key

        reason = self.reason

        reason_key = self.reason_key

        reason_params: dict[str, Any] | None | Unset
        if isinstance(self.reason_params, Unset):
            reason_params = UNSET
        elif isinstance(self.reason_params, ContainmentStatementReasonParamsType0):
            reason_params = self.reason_params.to_dict()
        else:
            reason_params = self.reason_params

        recommendation: None | str | Unset
        if isinstance(self.recommendation, Unset):
            recommendation = UNSET
        else:
            recommendation = self.recommendation

        recommendation_key: None | str | Unset
        if isinstance(self.recommendation_key, Unset):
            recommendation_key = UNSET
        else:
            recommendation_key = self.recommendation_key

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Level": level,
                "Protects": protects,
                "ProtectsKey": protects_key,
                "Reason": reason,
                "ReasonKey": reason_key,
            }
        )
        if reason_params is not UNSET:
            field_dict["ReasonParams"] = reason_params
        if recommendation is not UNSET:
            field_dict["Recommendation"] = recommendation
        if recommendation_key is not UNSET:
            field_dict["RecommendationKey"] = recommendation_key

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.containment_statement_reason_params_type_0 import ContainmentStatementReasonParamsType0  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        level = ContainmentLevelEnum(d.pop("Level"))

        protects = d.pop("Protects")

        protects_key = d.pop("ProtectsKey")

        reason = d.pop("Reason")

        reason_key = d.pop("ReasonKey")

        def _parse_reason_params(data: object) -> ContainmentStatementReasonParamsType0 | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                reason_params_type_0 = ContainmentStatementReasonParamsType0.from_dict(data)

                return reason_params_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ContainmentStatementReasonParamsType0 | None | Unset, data)

        reason_params = _parse_reason_params(d.pop("ReasonParams", UNSET))

        def _parse_recommendation(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        recommendation = _parse_recommendation(d.pop("Recommendation", UNSET))

        def _parse_recommendation_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        recommendation_key = _parse_recommendation_key(d.pop("RecommendationKey", UNSET))

        containment_statement = cls(
            level=level,
            protects=protects,
            protects_key=protects_key,
            reason=reason,
            reason_key=reason_key,
            reason_params=reason_params,
            recommendation=recommendation,
            recommendation_key=recommendation_key,
        )

        containment_statement.additional_properties = d
        return containment_statement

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
