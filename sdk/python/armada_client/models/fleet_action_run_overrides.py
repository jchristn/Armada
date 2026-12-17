from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.run_approval_options_input import RunApprovalOptionsInput


T = TypeVar("T", bound="FleetActionRunOverrides")

_WIRE_NAMES = camel_names(
    "ApprovalOptions",
    "TimeoutSeconds",
    "RequiresCleanWorkingTree",
    "PipelineId",
)


@_attrs_define
class FleetActionRunOverrides:
    """
    Attributes:
        approval_options (None | RunApprovalOptionsInput | Unset):
        timeout_seconds (int | None | Unset):
        requires_clean_working_tree (bool | None | Unset):
        pipeline_id (None | str | Unset):
    """

    approval_options: None | RunApprovalOptionsInput | Unset = UNSET
    timeout_seconds: int | None | Unset = UNSET
    requires_clean_working_tree: bool | None | Unset = UNSET
    pipeline_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.run_approval_options_input import RunApprovalOptionsInput  # noqa: PLC0415

        approval_options: dict[str, Any] | None | Unset
        if isinstance(self.approval_options, Unset):
            approval_options = UNSET
        elif isinstance(self.approval_options, RunApprovalOptionsInput):
            approval_options = self.approval_options.to_dict()
        else:
            approval_options = self.approval_options

        timeout_seconds: int | None | Unset
        if isinstance(self.timeout_seconds, Unset):
            timeout_seconds = UNSET
        else:
            timeout_seconds = self.timeout_seconds

        requires_clean_working_tree: bool | None | Unset
        if isinstance(self.requires_clean_working_tree, Unset):
            requires_clean_working_tree = UNSET
        else:
            requires_clean_working_tree = self.requires_clean_working_tree

        pipeline_id: None | str | Unset
        if isinstance(self.pipeline_id, Unset):
            pipeline_id = UNSET
        else:
            pipeline_id = self.pipeline_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if approval_options is not UNSET:
            field_dict["ApprovalOptions"] = approval_options
        if timeout_seconds is not UNSET:
            field_dict["TimeoutSeconds"] = timeout_seconds
        if requires_clean_working_tree is not UNSET:
            field_dict["RequiresCleanWorkingTree"] = requires_clean_working_tree
        if pipeline_id is not UNSET:
            field_dict["PipelineId"] = pipeline_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.run_approval_options_input import RunApprovalOptionsInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_approval_options(data: object) -> None | RunApprovalOptionsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                approval_options_type_0 = RunApprovalOptionsInput.from_dict(data)

                return approval_options_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RunApprovalOptionsInput | Unset, data)

        approval_options = _parse_approval_options(d.pop("ApprovalOptions", UNSET))

        def _parse_timeout_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        timeout_seconds = _parse_timeout_seconds(d.pop("TimeoutSeconds", UNSET))

        def _parse_requires_clean_working_tree(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        requires_clean_working_tree = _parse_requires_clean_working_tree(d.pop("RequiresCleanWorkingTree", UNSET))

        def _parse_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_id = _parse_pipeline_id(d.pop("PipelineId", UNSET))

        fleet_action_run_overrides = cls(
            approval_options=approval_options,
            timeout_seconds=timeout_seconds,
            requires_clean_working_tree=requires_clean_working_tree,
            pipeline_id=pipeline_id,
        )

        fleet_action_run_overrides.additional_properties = d
        return fleet_action_run_overrides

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
