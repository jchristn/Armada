from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_preview_limit_text_params_type_0 import AuthorityPreviewLimitTextParamsType0


T = TypeVar("T", bound="AuthorityPreviewLimit")

_WIRE_NAMES = camel_names(
    "Text",
    "TextKey",
    "TextParams",
)


@_attrs_define
class AuthorityPreviewLimit:
    """
    Attributes:
        text (str):
        text_key (str):
        text_params (AuthorityPreviewLimitTextParamsType0 | None | Unset):
    """

    text: str
    text_key: str
    text_params: AuthorityPreviewLimitTextParamsType0 | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.authority_preview_limit_text_params_type_0 import AuthorityPreviewLimitTextParamsType0  # noqa: PLC0415

        text = self.text

        text_key = self.text_key

        text_params: dict[str, Any] | None | Unset
        if isinstance(self.text_params, Unset):
            text_params = UNSET
        elif isinstance(self.text_params, AuthorityPreviewLimitTextParamsType0):
            text_params = self.text_params.to_dict()
        else:
            text_params = self.text_params

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Text": text,
                "TextKey": text_key,
            }
        )
        if text_params is not UNSET:
            field_dict["TextParams"] = text_params

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_preview_limit_text_params_type_0 import AuthorityPreviewLimitTextParamsType0  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        text = d.pop("Text")

        text_key = d.pop("TextKey")

        def _parse_text_params(data: object) -> AuthorityPreviewLimitTextParamsType0 | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                text_params_type_0 = AuthorityPreviewLimitTextParamsType0.from_dict(data)

                return text_params_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AuthorityPreviewLimitTextParamsType0 | None | Unset, data)

        text_params = _parse_text_params(d.pop("TextParams", UNSET))

        authority_preview_limit = cls(
            text=text,
            text_key=text_key,
            text_params=text_params,
        )

        authority_preview_limit.additional_properties = d
        return authority_preview_limit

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
