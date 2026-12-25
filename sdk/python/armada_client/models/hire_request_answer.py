from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.hire_request_input import HireRequestInput


T = TypeVar("T", bound="HireRequestAnswer")

_WIRE_NAMES = camel_names(
    "Hire",
    "Reason",
    "ArgumentsBasis",
)


@_attrs_define
class HireRequestAnswer:
    """
    Attributes:
        hire (HireRequestInput | None | Unset):
        reason (None | str | Unset):
        arguments_basis (None | str | Unset):
    """

    hire: HireRequestInput | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    arguments_basis: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.hire_request_input import HireRequestInput  # noqa: PLC0415

        hire: dict[str, Any] | None | Unset
        if isinstance(self.hire, Unset):
            hire = UNSET
        elif isinstance(self.hire, HireRequestInput):
            hire = self.hire.to_dict()
        else:
            hire = self.hire

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        arguments_basis: None | str | Unset
        if isinstance(self.arguments_basis, Unset):
            arguments_basis = UNSET
        else:
            arguments_basis = self.arguments_basis

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if hire is not UNSET:
            field_dict["Hire"] = hire
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if arguments_basis is not UNSET:
            field_dict["ArgumentsBasis"] = arguments_basis

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.hire_request_input import HireRequestInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_hire(data: object) -> HireRequestInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                hire_type_0 = HireRequestInput.from_dict(data)

                return hire_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(HireRequestInput | None | Unset, data)

        hire = _parse_hire(d.pop("Hire", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_arguments_basis(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        arguments_basis = _parse_arguments_basis(d.pop("ArgumentsBasis", UNSET))

        hire_request_answer = cls(
            hire=hire,
            reason=reason,
            arguments_basis=arguments_basis,
        )

        hire_request_answer.additional_properties = d
        return hire_request_answer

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
