from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GitHubPullRequestCheck")

_WIRE_NAMES = camel_names(
    "Name",
    "Status",
    "Conclusion",
    "DetailsUrl",
)


@_attrs_define
class GitHubPullRequestCheck:
    """
    Attributes:
        name (str):
        status (str):
        conclusion (None | str | Unset):
        details_url (None | str | Unset):
    """

    name: str
    status: str
    conclusion: None | str | Unset = UNSET
    details_url: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        status = self.status

        conclusion: None | str | Unset
        if isinstance(self.conclusion, Unset):
            conclusion = UNSET
        else:
            conclusion = self.conclusion

        details_url: None | str | Unset
        if isinstance(self.details_url, Unset):
            details_url = UNSET
        else:
            details_url = self.details_url

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Status": status,
            }
        )
        if conclusion is not UNSET:
            field_dict["Conclusion"] = conclusion
        if details_url is not UNSET:
            field_dict["DetailsUrl"] = details_url

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        status = d.pop("Status")

        def _parse_conclusion(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conclusion = _parse_conclusion(d.pop("Conclusion", UNSET))

        def _parse_details_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        details_url = _parse_details_url(d.pop("DetailsUrl", UNSET))

        git_hub_pull_request_check = cls(
            name=name,
            status=status,
            conclusion=conclusion,
            details_url=details_url,
        )

        git_hub_pull_request_check.additional_properties = d
        return git_hub_pull_request_check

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
