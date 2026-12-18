from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.retune_trial_options import RetuneTrialOptions


T = TypeVar("T", bound="TrialStartRequest")

_WIRE_NAMES = camel_names(
    "RevisionNumber",
    "Options",
    "Reason",
)


@_attrs_define
class TrialStartRequest:
    """
    Attributes:
        revision_number (int | Unset):
        options (RetuneTrialOptions | Unset):
        reason (None | str | Unset):
    """

    revision_number: int | Unset = UNSET
    options: RetuneTrialOptions | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        revision_number = self.revision_number

        options: dict[str, Any] | Unset = UNSET
        if not isinstance(self.options, Unset):
            options = self.options.to_dict()

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if revision_number is not UNSET:
            field_dict["RevisionNumber"] = revision_number
        if options is not UNSET:
            field_dict["Options"] = options
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.retune_trial_options import RetuneTrialOptions  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        revision_number = d.pop("RevisionNumber", UNSET)

        _options = d.pop("Options", UNSET)
        options: RetuneTrialOptions | Unset
        if isinstance(_options, Unset):
            options = UNSET
        else:
            options = RetuneTrialOptions.from_dict(_options)

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        trial_start_request = cls(
            revision_number=revision_number,
            options=options,
            reason=reason,
        )

        trial_start_request.additional_properties = d
        return trial_start_request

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
