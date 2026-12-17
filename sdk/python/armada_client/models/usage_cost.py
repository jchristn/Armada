from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UsageCost")

_WIRE_NAMES = camel_names(
    "Currency",
    "RecordCount",
    "PricedRecordCount",
    "UnpricedRecordCount",
    "ReportedRecordCount",
    "PricedTokens",
    "UnpricedTokens",
    "Coverage",
    "Partial",
    "Amount",
    "ReportedAmount",
    "Basis",
    "UnpricedModels",
)


@_attrs_define
class UsageCost:
    """
    Attributes:
        currency (str):
        record_count (int):
        priced_record_count (int):
        unpriced_record_count (int):
        reported_record_count (int):
        priced_tokens (int):
        unpriced_tokens (int):
        coverage (float):
        partial (bool):
        amount (float | None | Unset):
        reported_amount (float | None | Unset):
        basis (None | str | Unset):
        unpriced_models (list[str] | None | Unset):
    """

    currency: str
    record_count: int
    priced_record_count: int
    unpriced_record_count: int
    reported_record_count: int
    priced_tokens: int
    unpriced_tokens: int
    coverage: float
    partial: bool
    amount: float | None | Unset = UNSET
    reported_amount: float | None | Unset = UNSET
    basis: None | str | Unset = UNSET
    unpriced_models: list[str] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        currency = self.currency

        record_count = self.record_count

        priced_record_count = self.priced_record_count

        unpriced_record_count = self.unpriced_record_count

        reported_record_count = self.reported_record_count

        priced_tokens = self.priced_tokens

        unpriced_tokens = self.unpriced_tokens

        coverage = self.coverage

        partial = self.partial

        amount: float | None | Unset
        if isinstance(self.amount, Unset):
            amount = UNSET
        else:
            amount = self.amount

        reported_amount: float | None | Unset
        if isinstance(self.reported_amount, Unset):
            reported_amount = UNSET
        else:
            reported_amount = self.reported_amount

        basis: None | str | Unset
        if isinstance(self.basis, Unset):
            basis = UNSET
        else:
            basis = self.basis

        unpriced_models: list[str] | None | Unset
        if isinstance(self.unpriced_models, Unset):
            unpriced_models = UNSET
        elif isinstance(self.unpriced_models, list):
            unpriced_models = self.unpriced_models

        else:
            unpriced_models = self.unpriced_models

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Currency": currency,
                "RecordCount": record_count,
                "PricedRecordCount": priced_record_count,
                "UnpricedRecordCount": unpriced_record_count,
                "ReportedRecordCount": reported_record_count,
                "PricedTokens": priced_tokens,
                "UnpricedTokens": unpriced_tokens,
                "Coverage": coverage,
                "Partial": partial,
            }
        )
        if amount is not UNSET:
            field_dict["Amount"] = amount
        if reported_amount is not UNSET:
            field_dict["ReportedAmount"] = reported_amount
        if basis is not UNSET:
            field_dict["Basis"] = basis
        if unpriced_models is not UNSET:
            field_dict["UnpricedModels"] = unpriced_models

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        currency = d.pop("Currency")

        record_count = d.pop("RecordCount")

        priced_record_count = d.pop("PricedRecordCount")

        unpriced_record_count = d.pop("UnpricedRecordCount")

        reported_record_count = d.pop("ReportedRecordCount")

        priced_tokens = d.pop("PricedTokens")

        unpriced_tokens = d.pop("UnpricedTokens")

        coverage = d.pop("Coverage")

        partial = d.pop("Partial")

        def _parse_amount(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        amount = _parse_amount(d.pop("Amount", UNSET))

        def _parse_reported_amount(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        reported_amount = _parse_reported_amount(d.pop("ReportedAmount", UNSET))

        def _parse_basis(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        basis = _parse_basis(d.pop("Basis", UNSET))

        def _parse_unpriced_models(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                unpriced_models_type_0 = cast(list[str], data)

                return unpriced_models_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        unpriced_models = _parse_unpriced_models(d.pop("UnpricedModels", UNSET))

        usage_cost = cls(
            currency=currency,
            record_count=record_count,
            priced_record_count=priced_record_count,
            unpriced_record_count=unpriced_record_count,
            reported_record_count=reported_record_count,
            priced_tokens=priced_tokens,
            unpriced_tokens=unpriced_tokens,
            coverage=coverage,
            partial=partial,
            amount=amount,
            reported_amount=reported_amount,
            basis=basis,
            unpriced_models=unpriced_models,
        )

        usage_cost.additional_properties = d
        return usage_cost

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
