from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.prompt_variant_enum import PromptVariantEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_assignment_override_input import CaptainAssignmentOverrideInput


T = TypeVar("T", bound="BatteryRunRequest")

_WIRE_NAMES = camel_names(
    "Packs",
    "CaptainId",
    "RunCount",
    "Seed",
    "CreateFixtureVessel",
    "PromptVariant",
    "Pipeline",
    "CaptainOverrides",
)


@_attrs_define
class BatteryRunRequest:
    """
    Attributes:
        packs (list[str] | Unset):
        captain_id (None | str | Unset):
        run_count (int | None | Unset):
        seed (int | None | Unset):
        create_fixture_vessel (bool | Unset):
        prompt_variant (None | PromptVariantEnum | Unset):
        pipeline (None | str | Unset):
        captain_overrides (list[CaptainAssignmentOverrideInput] | None | Unset):
    """

    packs: list[str] | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    run_count: int | None | Unset = UNSET
    seed: int | None | Unset = UNSET
    create_fixture_vessel: bool | Unset = UNSET
    prompt_variant: None | PromptVariantEnum | Unset = UNSET
    pipeline: None | str | Unset = UNSET
    captain_overrides: list[CaptainAssignmentOverrideInput] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        packs: list[str] | Unset = UNSET
        if not isinstance(self.packs, Unset):
            packs = self.packs

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        run_count: int | None | Unset
        if isinstance(self.run_count, Unset):
            run_count = UNSET
        else:
            run_count = self.run_count

        seed: int | None | Unset
        if isinstance(self.seed, Unset):
            seed = UNSET
        else:
            seed = self.seed

        create_fixture_vessel = self.create_fixture_vessel

        prompt_variant: None | str | Unset
        if isinstance(self.prompt_variant, Unset):
            prompt_variant = UNSET
        elif isinstance(self.prompt_variant, PromptVariantEnum):
            prompt_variant = self.prompt_variant.value
        else:
            prompt_variant = self.prompt_variant

        pipeline: None | str | Unset
        if isinstance(self.pipeline, Unset):
            pipeline = UNSET
        else:
            pipeline = self.pipeline

        captain_overrides: list[dict[str, Any]] | None | Unset
        if isinstance(self.captain_overrides, Unset):
            captain_overrides = UNSET
        elif isinstance(self.captain_overrides, list):
            captain_overrides = []
            for captain_overrides_type_0_item_data in self.captain_overrides:
                captain_overrides_type_0_item = captain_overrides_type_0_item_data.to_dict()
                captain_overrides.append(captain_overrides_type_0_item)

        else:
            captain_overrides = self.captain_overrides

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if packs is not UNSET:
            field_dict["Packs"] = packs
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if run_count is not UNSET:
            field_dict["RunCount"] = run_count
        if seed is not UNSET:
            field_dict["Seed"] = seed
        if create_fixture_vessel is not UNSET:
            field_dict["CreateFixtureVessel"] = create_fixture_vessel
        if prompt_variant is not UNSET:
            field_dict["PromptVariant"] = prompt_variant
        if pipeline is not UNSET:
            field_dict["Pipeline"] = pipeline
        if captain_overrides is not UNSET:
            field_dict["CaptainOverrides"] = captain_overrides

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_assignment_override_input import CaptainAssignmentOverrideInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        packs = cast(list[str], d.pop("Packs", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_run_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        run_count = _parse_run_count(d.pop("RunCount", UNSET))

        def _parse_seed(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        seed = _parse_seed(d.pop("Seed", UNSET))

        create_fixture_vessel = d.pop("CreateFixtureVessel", UNSET)

        def _parse_prompt_variant(data: object) -> None | PromptVariantEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                prompt_variant_type_0 = PromptVariantEnum(data)

                return prompt_variant_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | PromptVariantEnum | Unset, data)

        prompt_variant = _parse_prompt_variant(d.pop("PromptVariant", UNSET))

        def _parse_pipeline(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline = _parse_pipeline(d.pop("Pipeline", UNSET))

        def _parse_captain_overrides(data: object) -> list[CaptainAssignmentOverrideInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                captain_overrides_type_0 = []
                _captain_overrides_type_0 = data
                for captain_overrides_type_0_item_data in _captain_overrides_type_0:
                    captain_overrides_type_0_item = CaptainAssignmentOverrideInput.from_dict(
                        captain_overrides_type_0_item_data
                    )

                    captain_overrides_type_0.append(captain_overrides_type_0_item)

                return captain_overrides_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[CaptainAssignmentOverrideInput] | None | Unset, data)

        captain_overrides = _parse_captain_overrides(d.pop("CaptainOverrides", UNSET))

        battery_run_request = cls(
            packs=packs,
            captain_id=captain_id,
            run_count=run_count,
            seed=seed,
            create_fixture_vessel=create_fixture_vessel,
            prompt_variant=prompt_variant,
            pipeline=pipeline,
            captain_overrides=captain_overrides,
        )

        battery_run_request.additional_properties = d
        return battery_run_request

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
